using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AILZ80ASM.Assembler
{
    public class AsmList
    {
        public enum NestedCodeTypeEnum
        {
            Macro,
            Repeat,
        }

        public enum ListStatusEnum
        {
            Normal,
            SourceOnly,
        }

        private Stack<NestedCodeTypeEnum> _nestedCodeTypes;
        private NestedCodeTypeEnum _firstNestedCodeType;
        private int _nestedCodeCount;

        public UInt32? OutputAddress { get; set; }
        public UInt32? ProgramAddress { get; set; }
        public byte[] Bin { get; set; }
        public string Status { get; set; }
        public Stack<NestedCodeTypeEnum> NestedCodeTypes
        {
            get
            {
                if (_nestedCodeTypes == null && _nestedCodeCount > 0)
                {
                    _nestedCodeTypes = new Stack<NestedCodeTypeEnum>(_nestedCodeCount);
                    for (int i = 0; i < _nestedCodeCount; i++)
                    {
                        _nestedCodeTypes.Push(_firstNestedCodeType);
                    }
                }
                return _nestedCodeTypes;
            }
            set
            {
                _nestedCodeTypes = value;
                _nestedCodeCount = value?.Count ?? 0;
            }
        }
        internal bool HasNestedCode => _nestedCodeCount > 0 || (_nestedCodeTypes != null && _nestedCodeTypes.Count > 0);
        public string Source { get; set; }
        public int OutputLineIndex { get; set; }
        public int OutputLineCount { get; set; }
        public ListStatusEnum ListStatus { get; set; }
        public Error.ErrorCodeEnum? ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public bool IsBinaryFile { get; set; }

        private AsmList()
        {
        }

        /*
        // 必要になったら有効にする
        public static AsmList CreateFileInfoBOF(FileInfo fileInfo, AsmEnum.EncodeModeEnum encodeMode)
        {
            return CreateSourceOnly($"[BOF:{fileInfo.Name}:{encodeMode}]");
        }
        */

        public static AsmList CreateFileInfoEOF(FileInfo fileInfo, int length)
        {
            return CreateSourceOnly($"[EOF:{fileInfo.Name}:{length}]");
        }

        public static AsmList CreateFileInfoEOF(FileInfo fileInfo, AsmEnum.EncodeModeEnum encodeMode)
        {
            return CreateSourceOnly($"[EOF:{fileInfo.Name}:{encodeMode}]");
        }

        public static AsmList CreateSourceOnly(string target)
        {
            return Create(default(UInt32?), default(UInt32?), default(Error.ErrorCodeEnum?), "", default(byte[]), "", target, false, ListStatusEnum.SourceOnly);
        }

        public static AsmList CreateSource(string target)
        {
            return Create(default(UInt32?), default(UInt32?), default(Error.ErrorCodeEnum?), "", default(byte[]), "", target, false, ListStatusEnum.Normal);
        }

        public static AsmList CreateSource(string target, Error.ErrorCodeEnum? errorCode, string errorMessage)
        {
            return Create(default(UInt32?), default(UInt32?), errorCode, errorMessage, default(byte[]), "", target, false, ListStatusEnum.Normal);
        }

        public static AsmList CreateLineItem(LineItem lineItem)
        {
            return CreateSource(lineItem.LineString, lineItem?.ErrorLineItem?.ErrorCode, lineItem?.ErrorLineItem?.ErrorMessage);
        }

        public static AsmList CreateLineItem(LineItem lineItem, AsmAddress asmAddress)
        {
            return Create(default(UInt32?), asmAddress.Program, lineItem?.ErrorLineItem?.ErrorCode, lineItem?.ErrorLineItem?.ErrorMessage, default(byte[]), "", lineItem.LineString, false, ListStatusEnum.Normal);
        }

        public static AsmList CreateLineItemCommentOut(LineItem lineItem)
        {
            return CreateSource($";{lineItem.LineString}", lineItem?.ErrorLineItem?.ErrorCode, lineItem?.ErrorLineItem?.ErrorMessage);
        }

        public static AsmList CreateLineItemEqual(Label equLabel, LineItem lineItem)
        {
            var programAddress = default(UInt32?);

            if (equLabel != default &&
                equLabel.DataType == Label.DataTypeEnum.Value && equLabel.Value.ValueType.HasFlag(AILight.AIValue.ValueTypeEnum.Int32))
            {
                programAddress = equLabel.Value.ConvertTo<UInt32>();
            }
            
            return CreateLineItem(default(UInt32?), programAddress, default(byte[]), "", lineItem);
        }

        public static AsmList CreateLineItemEnum(UInt32 value, LineItem lineItem)
        {
            var programAddress = default(UInt32?);

            programAddress = value;

            return CreateLineItem(default(UInt32?), programAddress, default(byte[]), "", lineItem);
        }

        public static AsmList CreateLineItemEnd(LineItem lineItem)
        {
            return CreateLineItem(default(UInt32?), default(UInt32?), default(byte[]), "", lineItem);
        }

        public static AsmList CreateLineItemEndDefine(UInt16? entryPoint, LineItem lineItem)
        {
            return CreateLineItem(default(UInt32?), entryPoint, default(byte[]), "", lineItem);
        }

        public static AsmList CreateLineItemORG(AsmAddress address, AsmLength length, LineItem lineItem)
        {
            return CreateLineItem(new AsmAddress(address, length), default(byte[]), "", lineItem);
        }

        public static AsmList CreateLineItemBinaryFile(AsmAddress asmAdddress, Error.ErrorCodeEnum? errorCode, string errorMessage, byte[] bin)
        {
            return Create(asmAdddress.Output, asmAdddress.Program, errorCode, errorMessage, bin, "", "", true, ListStatusEnum.Normal);
        }

        public static AsmList CreateLineItem(AsmAddress asmAdddress, Error.ErrorCodeEnum? errorCode, string errorMessage, byte[] bin)
        {
            return Create(asmAdddress.Output, asmAdddress.Program, errorCode, errorMessage, bin, "", "", false, ListStatusEnum.Normal);
        }

        public static AsmList CreateLineItem(AsmAddress asmAdddress, byte[] bin, string status, LineItem lineItem)
        {
            return CreateLineItem(asmAdddress.Output, asmAdddress.Program, bin, status, lineItem);
        }

        public static AsmList CreateLineItem(UInt32? outputAddress, UInt32? programAddress, byte[] bin, string status, LineItem lineItem)
        {
            return Create(outputAddress, programAddress, lineItem?.ErrorLineItem?.ErrorCode, lineItem?.ErrorLineItem?.ErrorMessage, bin, status, lineItem.LineString, false, ListStatusEnum.Normal);
        }

        public static AsmList Create(UInt32? outputAddress, UInt32? programAddress, Error.ErrorCodeEnum? errorCode, string errorMessage, byte[] bin, string status, string source, bool binaryFile, ListStatusEnum listStatus)
        {
            return new AsmList
            {
                OutputAddress = outputAddress,
                ProgramAddress = programAddress,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage,
                Bin = bin,
                Status = status,
                Source = source,
                ListStatus = listStatus,
                OutputLineIndex = 0,
                IsBinaryFile = binaryFile
            };
        }

        private const string HexChars = "0123456789ABCDEF";

        private static void WriteHex6(Span<char> dest, uint val)
        {
            dest[0] = HexChars[(int)((val >> 20) & 0xF)];
            dest[1] = HexChars[(int)((val >> 16) & 0xF)];
            dest[2] = HexChars[(int)((val >> 12) & 0xF)];
            dest[3] = HexChars[(int)((val >> 8) & 0xF)];
            dest[4] = HexChars[(int)((val >> 4) & 0xF)];
            dest[5] = HexChars[(int)(val & 0xF)];
        }

        private static void WriteHex4(Span<char> dest, uint val)
        {
            dest[0] = HexChars[(int)((val >> 12) & 0xF)];
            dest[1] = HexChars[(int)((val >> 8) & 0xF)];
            dest[2] = HexChars[(int)((val >> 4) & 0xF)];
            dest[3] = HexChars[(int)(val & 0xF)];
        }

        private static void WriteBinHex(Span<char> dest, byte[] bin)
        {
            for (int i = 0; i < bin.Length; i++)
            {
                byte b = bin[i];
                dest[i * 2] = HexChars[b >> 4];
                dest[i * 2 + 1] = HexChars[b & 0xF];
            }
        }

        internal void WriteTo(StreamWriter writer, AsmEnum.ListFormatEnum listFormat, int tabSize, bool listOmitBinaryFile)
        {
            if (this.ListStatus == ListStatusEnum.SourceOnly)
            {
                var src = GetReplaseTab(this.Source, tabSize);
                OutputLineCount = 1;
                writer.WriteLine(src);
                return;
            }

            int binaryLength = listFormat == AsmEnum.ListFormatEnum.Simple ? 14 : 16;
            bool isSpecialProgramAddr = ProgramAddress.HasValue &&
                                        ProgramAddress.Value > UInt16.MaxValue &&
                                        (ProgramAddress.Value & 0xFFFF8000) != 0xFFFF8000;
            bool hasError = ErrorCode.HasValue && Error.GetErrorType(ErrorCode.Value) == Error.ErrorTypeEnum.Error;
            var statusStr = this.Status ?? "";

            if (this.ListStatus == ListStatusEnum.Normal &&
                !hasError &&
                !isSpecialProgramAddr &&
                (this.Bin == default || this.Bin.Length * 2 <= binaryLength) &&
                statusStr.Length <= 2)
            {
                Span<char> prefix = stackalloc char[32];
                prefix.Fill(' ');
                char nestedChar = HasNestedCode ? '+' : ' ';
                int prefixLen;

                switch (listFormat)
                {
                    case AsmEnum.ListFormatEnum.Simple:
                        prefixLen = 24;
                        if (ProgramAddress.HasValue) WriteHex4(prefix.Slice(2, 4), ProgramAddress.Value);
                        if (this.Bin != default && this.Bin.Length > 0) WriteBinHex(prefix.Slice(8), this.Bin);
                        prefix[23] = nestedChar;
                        break;
                    case AsmEnum.ListFormatEnum.Middle:
                        prefixLen = 25;
                        if (ProgramAddress.HasValue) WriteHex4(prefix.Slice(0, 4), ProgramAddress.Value);
                        if (this.Bin != default && this.Bin.Length > 0) WriteBinHex(prefix.Slice(5), this.Bin);
                        if (statusStr.Length == 1) prefix[22] = statusStr[0];
                        else if (statusStr.Length == 2) { prefix[21] = statusStr[0]; prefix[22] = statusStr[1]; }
                        prefix[24] = nestedChar;
                        break;
                    case AsmEnum.ListFormatEnum.Full:
                        prefixLen = 32;
                        if (OutputAddress.HasValue) WriteHex6(prefix.Slice(0, 6), OutputAddress.Value);
                        if (ProgramAddress.HasValue) WriteHex4(prefix.Slice(7, 4), ProgramAddress.Value);
                        if (this.Bin != default && this.Bin.Length > 0) WriteBinHex(prefix.Slice(12), this.Bin);
                        if (statusStr.Length == 1) prefix[29] = statusStr[0];
                        else if (statusStr.Length == 2) { prefix[28] = statusStr[0]; prefix[29] = statusStr[1]; }
                        prefix[31] = nestedChar;
                        break;
                    default:
                        OutputLineCount = 1;
                        writer.WriteLine();
                        return;
                }

                var source = GetReplaseTab(this.Source, tabSize);
                OutputLineCount = 1;
                writer.Write(prefix.Slice(0, prefixLen));
                writer.WriteLine(source);
                return;
            }

            writer.WriteLine(ToString(listFormat, tabSize, listOmitBinaryFile));
        }

        public override string ToString()
        {
            return ToString(AsmEnum.ListFormatEnum.Full, 4, false);
        }

        public string ToString(AsmEnum.ListFormatEnum listFormat, int tabSize, bool listOmitBinaryFile)
        {
            var address1 = OutputAddress.HasValue ? $"{OutputAddress:X6}" : "";
            var address2 = "";
            if (ProgramAddress.HasValue && 
                ProgramAddress.Value > UInt16.MaxValue &&
               (ProgramAddress.Value & 0xFFFF8000) != 0xFFFF8000)
            {
                if (string.IsNullOrEmpty(address1) && ProgramAddress <= 0xFFFFFF)
                {
                    address1 = $"    {ProgramAddress / 0x10000:X2}";
                    address2 = $"{ProgramAddress & 0xFFFF:X4}";
                }
                else
                {
                    address1 = $"    --";
                    address2 = $"{ProgramAddress & 0xFFFF:X4}";
                }
            }
            else
            {
                address2 = ProgramAddress.HasValue ? $"{(ProgramAddress & 0xFFFF):X4}" : "";
            }
            var codeType = "";
            var status = this.Status;
            var source = GetReplaseTab(this.Source, tabSize);
            var binaryLength = listFormat switch
            {
                AsmEnum.ListFormatEnum.Simple => 14,
                _ => 16,
            };

            string binary;
            if (ErrorCode.HasValue && Error.GetErrorType(ErrorCode.Value) == Error.ErrorTypeEnum.Error)
            {
                binary = $"**** {ErrorCode} ****";
            }
            else if (this.Bin != default && this.Bin.Length > binaryLength)
            {
                var startBin = this.Bin[0];
                if (this.Bin.Count(m => m == startBin) == this.Bin.Length)
                {
                    // 同一の値を出力するときに、省略表示する
                    binary = $"{startBin:X2} LEN:{this.Bin.Length}";
                }
                else if (listOmitBinaryFile)
                {
                    var headHex = Convert.ToHexString(this.Bin, 0, binaryLength);
                    var lenString = $"LEN:{this.Bin.Length}";
                    var lenSpace = lenString.Length % 2 == 0 ? "" : " ";
                    lenString = $"..{lenSpace}{lenString}";
                    if (lenString.Length <= binaryLength)
                    {
                        binary = headHex.Substring(0, binaryLength - lenString.Length) + lenString;
                    }
                    else
                    {
                        binary = headHex.Substring(0, binaryLength - 2) + $"..LEN:{this.Bin.Length}";
                    }
                }
                else
                {
                    binary = Convert.ToHexString(this.Bin);
                }
            }
            else
            {
                binary = (this.Bin != default && this.Bin.Length > 0) ? Convert.ToHexString(this.Bin) : "";
            }

            if (HasNestedCode)
            {
                codeType = "+";
            }

            switch (this.ListStatus)
            {
                case ListStatusEnum.Normal:
                    if (binary.Length <= binaryLength)
                    {
                        address1 = address1.PadLeft(6);
                        address2 = address2.PadLeft(4);
                        status = status.PadLeft(2);
                        codeType = codeType.PadLeft(1);
                        var binaryString = binary.PadRight(binaryLength);
                        OutputLineCount = 1;

                        return listFormat switch
                        {
                            AsmEnum.ListFormatEnum.Simple => $"  {address2}  {binaryString} {codeType}{source}",
                            AsmEnum.ListFormatEnum.Middle => $"{address2} {binaryString}{status} {codeType}{source}",
                            AsmEnum.ListFormatEnum.Full => $"{address1} {address2} {binaryString}{status} {codeType}{source}",
                            _ => "",
                        };
                    }
                    else
                    {
                        int chunkCount = (binary.Length + binaryLength - 1) / binaryLength;
                        var results = new List<string>(chunkCount);
                        for (int pos = 0; pos < binary.Length; pos += binaryLength)
                        {
                            int len = Math.Min(binaryLength, binary.Length - pos);
                            var item = binary.Substring(pos, len);

                            address1 = address1.PadLeft(6);
                            address2 = address2.PadLeft(4);
                            status = status.PadLeft(2);
                            codeType = codeType.PadLeft(1);
                            var binaryString = item.PadRight(binaryLength);

                            switch (listFormat)
                            {
                                case AsmEnum.ListFormatEnum.Simple:
                                    results.Add($"  {address2}  {binaryString} {codeType}{source}");
                                    break;
                                case AsmEnum.ListFormatEnum.Middle:
                                    results.Add($"{address2} {binaryString}{status} {codeType}{source}");
                                    break;
                                case AsmEnum.ListFormatEnum.Full:
                                    results.Add($"{address1} {address2} {binaryString}{status} {codeType}{source}");
                                    break;
                                default:
                                    break;
                            }

                            // クリアする
                            address1 = "";
                            address2 = "";
                            status = "";
                            source = "";
                        }
                        OutputLineCount = results.Count == 0 ? 1 : results.Count;
                        return string.Join(Environment.NewLine, results);
                    }
                case ListStatusEnum.SourceOnly:
                    OutputLineCount = 1;
                    return source;
                default:
                    OutputLineCount = 1;
                    return "";
            }
        }

        /// <summary>
        /// 展開されるコードのタイプを設定
        /// </summary>
        /// <param name="codeType"></param>
        public void PushNestedCodeType(NestedCodeTypeEnum nestedCodeTypeEnum)
        {
            if (_nestedCodeTypes != null)
            {
                _nestedCodeTypes.Push(nestedCodeTypeEnum);
                _nestedCodeCount = _nestedCodeTypes.Count;
                return;
            }

            if (_nestedCodeCount == 0)
            {
                _firstNestedCodeType = nestedCodeTypeEnum;
                _nestedCodeCount = 1;
            }
            else if (_firstNestedCodeType == nestedCodeTypeEnum)
            {
                _nestedCodeCount++;
            }
            else
            {
                _nestedCodeTypes = new Stack<NestedCodeTypeEnum>(_nestedCodeCount + 2);
                for (int i = 0; i < _nestedCodeCount; i++)
                {
                    _nestedCodeTypes.Push(_firstNestedCodeType);
                }
                _nestedCodeTypes.Push(nestedCodeTypeEnum);
                _nestedCodeCount++;
            }
        }

        private static string GetReplaseTab(string target, int tabLength)
        {
            if (string.IsNullOrEmpty(target) || target.IndexOf('\t') < 0)
            {
                return target ?? "";
            }

            var sb = new StringBuilder(target.Length + 16);
            var counter = 0;

            for (int i = 0; i < target.Length; i++)
            {
                char item = target[i];
                if (item == '\t')
                {
                    var spaceCount = tabLength;
                    if (spaceCount != counter)
                    {
                        spaceCount -= counter;
                    }
                    sb.Append(' ', spaceCount);
                    counter = 0;
                }
                else if (item <= 0x7F)
                {
                    sb.Append(item);
                    counter += 1;
                }
                else
                {
                    sb.Append(item);
                    counter += 2;
                }

                if (counter > tabLength)
                {
                    counter -= tabLength;
                }
            }

            return sb.ToString();
        }

    }
}
