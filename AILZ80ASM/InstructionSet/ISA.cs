using AILZ80ASM.AILight;
using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AILZ80ASM.InstructionSet
{
    public class ISA
    {
        public enum EndiannessEnum
        {
            LittleEndian,
            BigEndian,
        }

        protected InstructionSet InstructionSet { get; private set; }
        public EndiannessEnum Endianness { get; protected set; } = EndiannessEnum.LittleEndian;
        private Dictionary<string, AssembleCacheResult> AssembleCacheResultDic { get; set; } = new Dictionary<string, AssembleCacheResult>();

        protected ISA(InstructionSet instructionSet)
        {
            InstructionSet = instructionSet;
        }

        /// <summary>
        /// レジスター名と一致するか？
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public bool IsMatchRegisterName(string target)
        {
            return InstructionSet.RegisterAndFlagNamesSet?.Contains(target) ?? false;
        }

        /// <summary>
        /// 命令名と一致するか？
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public bool IsMatchInstructionName(string target)
        {
            return InstructionSet.InstructionNamesSet?.Contains(target) ?? false;
        }


        public virtual AssembleParseResult ParseInstruction(string instuction)
        {
            throw new NotImplementedException();
        }

        private static AssembleCacheResult BuildCacheResult(InstructionItem item, Match matched)
        {
            var opCodes = (string[])item.OPCode.Clone();
            var patches = new List<AssembleValuePatch>(2);

            foreach (Group group in matched.Groups)
            {
                var key = group.Name;
                var value = group.Value;
                if (item.InstructionRegisterDic.TryGetValue(key, out var regDef) &&
                    regDef.InstructionRegisterMode == InstructionRegister.InstructionRegisterModeEnum.Register)
                {
                    var regItem = regDef.InstructionRegisterItems.FirstOrDefault(m => string.Equals(m.RegisterName, value, StringComparison.OrdinalIgnoreCase));
                    if (regItem != null && !string.IsNullOrEmpty(regDef.MnemonicBitName))
                    {
                        for (int i = 0; i < opCodes.Length; i++)
                        {
                            opCodes[i] = opCodes[i].Replace(regDef.MnemonicBitName, regItem.BitCode, StringComparison.Ordinal);
                        }
                    }
                }
                else if (item.InstructionValueDic.TryGetValue(value, out var valDef))
                {
                    int argIdx = -1;
                    if (value.Length >= 2 && int.TryParse(value.AsSpan(1), out var parsedIdx))
                    {
                        argIdx = parsedIdx - 1;
                    }

                    var patch = new AssembleValuePatch
                    {
                        ArgIndex = argIdx,
                        ArgKey = value,
                        Mode = valDef.InstructionRegisterMode,
                        ByteIndex = -1,
                        LowByteIndex = -1,
                        BitShift = 0,
                    };

                    if (valDef.InstructionRegisterMode == InstructionRegister.InstructionRegisterModeEnum.Value16Bit)
                    {
                        var names = valDef.MnemonicBitName.Split(',');
                        var highName = names[0];
                        var lowName = names[1];
                        for (int i = 0; i < opCodes.Length; i++)
                        {
                            if (opCodes[i].Contains(highName, StringComparison.Ordinal))
                            {
                                patch.ByteIndex = i;
                                opCodes[i] = opCodes[i].Replace(highName, "00000000", StringComparison.Ordinal);
                            }
                            if (opCodes[i].Contains(lowName, StringComparison.Ordinal))
                            {
                                patch.LowByteIndex = i;
                                opCodes[i] = opCodes[i].Replace(lowName, "00000000", StringComparison.Ordinal);
                            }
                        }
                    }
                    else if (!string.IsNullOrEmpty(valDef.MnemonicBitName))
                    {
                        var bitName = valDef.MnemonicBitName;
                        var zeroPad = new string('0', bitName.Length);
                        for (int i = 0; i < opCodes.Length; i++)
                        {
                            int pos = opCodes[i].IndexOf(bitName, StringComparison.Ordinal);
                            if (pos >= 0)
                            {
                                patch.ByteIndex = i;
                                patch.BitShift = 8 - (pos + bitName.Length);
                                opCodes[i] = opCodes[i].Replace(bitName, zeroPad, StringComparison.Ordinal);
                                break;
                            }
                        }
                    }

                    patches.Add(patch);
                }
            }

            var baseBytes = new byte[opCodes.Length];
            for (int i = 0; i < opCodes.Length; i++)
            {
                baseBytes[i] = Convert.ToByte(opCodes[i], 2);
            }

            return new AssembleCacheResult
            {
                InstructionItem = item,
                PreAssembleMatched = matched,
                ResolvedBaseBytes = baseBytes,
                ValuePatches = patches.Count == 0 ? Array.Empty<AssembleValuePatch>() : patches.ToArray(),
            };
        }

        /// <summary>
        /// プレアセンブルを行う
        /// </summary>
        /// <returns></returns>
        public virtual AssembleResult PreAssemble(string instruction)
        {
            // 多段で判別する
            // 正規表現で命令を判別する
            // 判別不能時に、分解したもので再度処理を行う
            if (instruction.Length == 0)
            {
                return default;
            }

            var parseResult = ParseInstruction(instruction);
            if (AssembleCacheResultDic.TryGetValue(parseResult.Instruction, out var assembleCacheResult))
            {
                return new AssembleResult { InstructionItem = assembleCacheResult.InstructionItem, ParseResult = parseResult, PreAssembleMatched = assembleCacheResult.PreAssembleMatched, CacheResult = assembleCacheResult };
            }
            else
            {
                if (InstructionSet.InstructionDic.TryGetValue(parseResult.InstructionForDic, out var instructionItem))
                {
                    foreach (var item in instructionItem)
                    {
                        var matched = item.Match(parseResult.Instruction);
                        if (matched.Success)
                        {
                            assembleCacheResult = BuildCacheResult(item, matched);
                            AssembleCacheResultDic.Add(parseResult.Instruction, assembleCacheResult);
                            return new AssembleResult { InstructionItem = item, ParseResult = parseResult, PreAssembleMatched = matched, CacheResult = assembleCacheResult };
                        }
                    }
                }
            }
            return default;
        }

        private static int EvalInt32(string expr, AsmLoad asmLoad, AsmAddress asmAddress)
        {
            if (AIMath.TryEvaluateFastInt32(expr, asmLoad, asmAddress, out int fastVal))
            {
                return fastVal;
            }
            return AIMath.Calculation(expr, asmLoad, asmAddress).ConvertTo<int>();
        }

        private static UInt16 EvalUInt16(string expr, AsmLoad asmLoad, AsmAddress asmAddress)
        {
            if (AIMath.TryEvaluateFastInt32(expr, asmLoad, asmAddress, out int fastVal))
            {
                if (fastVal < -65536 || fastVal > UInt16.MaxValue)
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0004, "16ビット数値型に変換できません。");
                }
                return (UInt16)fastVal;
            }
            return AIMath.Calculation(expr, asmLoad, asmAddress).ConvertTo<UInt16>();
        }

        public virtual void Assemble(AssembleResult assembleResult, AsmLoad asmLoad, AsmAddress asmAddress)
        {
            if (assembleResult == default)
            {
                throw new ArgumentNullException(nameof(assembleResult));
            }

            if (asmLoad == default)
            {
                throw new ArgumentNullException(nameof(asmLoad));
            }

            var cache = assembleResult.CacheResult;
            if (cache != null)
            {
                var patches = cache.ValuePatches;
                if (patches.Length == 0)
                {
                    assembleResult.AssembledBytes = cache.ResolvedBaseBytes;
                    return;
                }

                var bytes = (byte[])cache.ResolvedBaseBytes.Clone();
                var parseResult = assembleResult.ParseResult;

                for (int i = 0; i < patches.Length; i++)
                {
                    ref readonly var patch = ref patches[i];
                    var stringValue = parseResult.ArgumentDic[patch.ArgKey];
                    switch (patch.Mode)
                    {
                        case InstructionRegister.InstructionRegisterModeEnum.RelativeAddress8Bit:
                            {
                                var tmpValue16 = EvalUInt16(stringValue, asmLoad, asmAddress);
                                var offsetAddress = tmpValue16 - asmAddress.Program - 2;
                                if (offsetAddress < SByte.MinValue || offsetAddress > SByte.MaxValue)
                                {
                                    throw new AssembleOutOfRangeException(patch.Mode, offsetAddress, $"指定値: 0x{offsetAddress:x2}:{offsetAddress}");
                                }
                                bytes[patch.ByteIndex] |= (byte)(offsetAddress & 0xFF);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.Value0Bit:
                            {
                                var tmpValue16 = EvalUInt16(stringValue, asmLoad, asmAddress);
                                if (tmpValue16 != 0)
                                {
                                    throw new AssembleOutOfRangeException(patch.Mode, tmpValue16, $"指定値: 0x{tmpValue16:x2}:{tmpValue16}です。");
                                }
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.Value3Bit:
                            {
                                var tmpValue16 = EvalUInt16(stringValue, asmLoad, asmAddress);
                                if (tmpValue16 > 7)
                                {
                                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0002, "3", $"0x{tmpValue16:x2}:{tmpValue16}");
                                }
                                bytes[patch.ByteIndex] |= (byte)((tmpValue16 & 0x07) << patch.BitShift);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.Value8Bit:
                            {
                                var tmpValue = EvalInt32(stringValue, asmLoad, asmAddress);
                                if (tmpValue > 255 || tmpValue < -255)
                                {
                                    assembleResult.InnerAssembleException = new AssembleOutOfRangeException(patch.Mode, tmpValue, $"指定値: 0x{tmpValue:x2}:{tmpValue}");
                                }
                                if (tmpValue < -65536 || tmpValue > UInt16.MaxValue)
                                {
                                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0004, "16ビット数値型に変換できません。");
                                }

                                bytes[patch.ByteIndex] |= (byte)(tmpValue & 0xFF);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.Value8BitSigned:
                            {
                                var tmpValue = EvalInt32(stringValue, asmLoad, asmAddress);
                                if (tmpValue > 127 || tmpValue < -128)
                                {
                                    assembleResult.InnerAssembleException = new AssembleOutOfRangeException(patch.Mode, tmpValue, $"指定値: 0x{tmpValue:x2}:{tmpValue}");
                                }

                                bytes[patch.ByteIndex] |= (byte)(tmpValue & 0xFF);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.Value16Bit:
                            {
                                var tmpValue = EvalInt32(stringValue, asmLoad, asmAddress);
                                if (tmpValue > 65535 || tmpValue < -65535)
                                {
                                    assembleResult.InnerAssembleException = new AssembleOutOfRangeException(patch.Mode, tmpValue, $"指定値: 0x{tmpValue:x4}:{tmpValue}");
                                }

                                var tmpValue32 = (UInt32)tmpValue;
                                bytes[patch.ByteIndex] |= (byte)((tmpValue32 >> 8) & 0xFF);
                                bytes[patch.LowByteIndex] |= (byte)(tmpValue32 & 0xFF);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.InterruptModeValue:
                            {
                                var tmpValue16 = EvalUInt16(stringValue, asmLoad, asmAddress);
                                byte bits = tmpValue16 switch
                                {
                                    0 => 0b00,
                                    1 => 0b10,
                                    2 => 0b11,
                                    _ => throw new AssembleOutOfRangeException(patch.Mode, tmpValue16, $"指定値: 0x{tmpValue16:x4}:{tmpValue16}")
                                };
                                bytes[patch.ByteIndex] |= (byte)(bits << patch.BitShift);
                            }
                            break;
                        case InstructionRegister.InstructionRegisterModeEnum.RestartValue:
                            {
                                var tmpValue16 = EvalUInt16(stringValue, asmLoad, asmAddress);
                                byte bits = tmpValue16 switch
                                {
                                    0x00 => 0b000,
                                    0x08 => 0b001,
                                    0x10 => 0b010,
                                    0x18 => 0b011,
                                    0x20 => 0b100,
                                    0x28 => 0b101,
                                    0x30 => 0b110,
                                    0x38 => 0b111,
                                    _ => throw new AssembleOutOfRangeException(patch.Mode, tmpValue16, $"指定値: 0x{tmpValue16:x4}:{tmpValue16}")
                                };
                                bytes[patch.ByteIndex] |= (byte)(bits << patch.BitShift);
                            }
                            break;
                        default:
                            throw new InvalidOperationException();
                    }
                }

                assembleResult.AssembledBytes = bytes;
                return;
            }
        }

        public virtual byte[] ToBin(AssembleResult assembleResult)
        {
            if (assembleResult == null)
            {
                return null;
            }
            if (assembleResult.AssembledBytes != null)
            {
                return assembleResult.AssembledBytes;
            }
            return assembleResult.AssembledOPCodes?.Select(m => Convert.ToByte(m, 2)).ToArray();
        }

        private static string ConvertTo2BaseString(int value, int length)
        {
            var returnValue = Convert.ToString(value, 2).PadLeft(length, '0');
            var overString = returnValue.Substring(0, returnValue.Length - length);
            if ((value > 0 && overString.Contains("1")) ||
                (value < 0 && overString.Contains("0")))
            {
                throw new ErrorAssembleException(Error.ErrorCodeEnum.E0002, $"{length:0}", $"0x{value:x2}:{value}");
            }

            return returnValue.Substring(overString.Length);
        }
    }
}
