﻿using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AILZ80ASM.AILight
{
    public static partial class AIMath
    {
        //private static readonly string RegexPatternCharMap = @"^((?<charMap>@[^:]+:)\s*|)(""|')";
        private const string RegexPatternCharMap = @"^((?<charMap>@[^:]+:)\s*|)(?<atSymbol>@)?(""|')";
        [GeneratedRegex(RegexPatternCharMap, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternCharMap();
        private static Regex CompiledRegexPatternCharMap => GeneratedRegexPatternCharMap();

        private const string RegexPatternCharMapLabel = @"^((?<charMap>@.*\:)(?<label>[a-zA-Z0-9_]+))";
        [GeneratedRegex(RegexPatternCharMapLabel, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternCharMapLabel();
        private static Regex CompiledRegexPatternCharMapLabel => GeneratedRegexPatternCharMapLabel();

        public static readonly Dictionary<string, string[]> LabelOperatorDic = new Dictionary<string, string[]>
        {
            ["high"] = new[] { ".@H", ".@HIGH" },
            ["low"] = new[] { ".@L", ".@LOW" },
            ["text"] = new[] { ".@T", ".@TEXT" },
            ["exists"] = new[] { ".@E", ".@EXISTS" },
            ["backward"] = new[] { ".@B", ".@BACKWARD" },
            ["forward"] = new[] { ".@F", ".@FORWARD" },
            ["near"] = new[] { ".@NEAR" },
            ["far"] = new[] { ".@FAR" },
        };

        public static readonly string[] LabelOperatorStrings = LabelOperatorDic.SelectMany(m => m.Value).ToArray();

        internal static bool EndsWithLabelOperator(string labelName)
        {
            return LabelOperatorStrings.Any(m => labelName.EndsWith(m, StringComparison.OrdinalIgnoreCase));
        }

        internal static bool TryMapLabelOperator(ReadOnlySpan<char> operation, out string mappedOperation)
        {
            foreach (var kvp in LabelOperatorDic)
            {
                foreach (var shortHand in kvp.Value)
                {
                    if (operation.Equals(shortHand.AsSpan(), StringComparison.OrdinalIgnoreCase))
                    {
                        mappedOperation = kvp.Key;
                        return true;
                    }
                }
            }
            mappedOperation = default;
            return false;
        }

        public static bool TryParse(string value, out AIValue resultValue)
        {
            return TryCalculation(value, default(AsmLoad), default(AsmAddress?), null, out resultValue);
        }

        public static bool TryParse(string value, AsmLoad asmLoad, out AIValue resultValue)
        {
            return TryCalculation(value, asmLoad, default(AsmAddress?), null, out resultValue);
        }

        public static bool TryParse(string value, AsmLoad asmLoad, AsmAddress? asmAddress, out AIValue resultValue)
        {
            return TryCalculation(value, asmLoad, asmAddress, null, out resultValue);
        }

        public static AIValue Calculation(string value)
        {
            return Calculation(value, default(AsmLoad), default(AsmAddress?), null);
        }

        public static AIValue Calculation(string value, AsmLoad asmLoad)
        {
            return Calculation(value, asmLoad, default(AsmAddress?), null);
        }

        public static AIValue Calculation(string target, AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            return Calculation(target, asmLoad, asmAddress, null);
        }

        private static bool IsSimpleSingleValueToken(ReadOnlySpan<char> span)
        {
            if (span.IsEmpty || span[0] == '@')
            {
                return false;
            }
            if (span.StartsWith(".@@".AsSpan(), StringComparison.Ordinal))
            {
                return false;
            }
            for (int i = 0; i < span.Length; i++)
            {
                char ch = span[i];
                if (!AIValue.IsValueTokenChar(ch))
                {
                    return false;
                }
                if (ch == '.' && i + 1 < span.Length && span[i + 1] == '@')
                {
                    return false;
                }
            }
            return true;
        }

        internal static bool TryEvaluateFastInt32(string target, AsmLoad asmLoad, AsmAddress asmAddress, out int resultInt)
        {
            resultInt = 0;
            if (string.IsNullOrEmpty(target))
            {
                return false;
            }

            var span = target.AsSpan().Trim();
            if (span.IsEmpty)
            {
                return false;
            }

            if (span[0] != '+' && span[0] != '-' &&
                AIValue.TryParseNumberLiteral(span, out _, out var numVal, out var isOverflow))
            {
                if (isOverflow)
                {
                    return false;
                }
                resultInt = numVal;
                return true;
            }

            if (span.Length == 1 && span[0] == '$')
            {
                resultInt = asmAddress.Program;
                return true;
            }

            if (asmLoad != default && span[0] != '@' && span[0] != '#' && span[0] != '$')
            {
                bool simpleNoDot = true;
                for (int i = 0; i < span.Length; i++)
                {
                    char ch = span[i];
                    if (ch == '.' || !AIValue.IsValueTokenChar(ch))
                    {
                        simpleNoDot = false;
                        break;
                    }
                }
                if (simpleNoDot)
                {
                    var raw = span.Length == target.Length ? target : span.ToString();
                    if (asmLoad.TryFindSingleLabelFast(raw, out var lbl) &&
                        lbl != null &&
                        lbl.DataType == Label.DataTypeEnum.Value &&
                        (lbl.Value.ValueType & AIValue.ValueTypeEnum.Int32) != 0)
                    {
                        resultInt = lbl.Value.ValueInt32;
                        return true;
                    }
                    return false;
                }
            }

            if (asmLoad != default && RpnCache.TryGetValue(target, out var rvpns) && rvpns.Length <= 16)
            {
                Span<int> evalStack = stackalloc int[16];
                int sp = 0;
                for (int i = 0; i < rvpns.Length; i++)
                {
                    var tok = rvpns[i];
                    if (tok.ValueType == AIValue.ValueTypeEnum.Int32)
                    {
                        evalStack[sp++] = tok.ValueInt32;
                    }
                    else if (tok.ValueType == AIValue.ValueTypeEnum.None)
                    {
                        var raw = tok.OriginalValue;
                        if (raw == "$")
                        {
                            evalStack[sp++] = asmAddress.Program;
                        }
                        else if (raw.Length > 0 && raw[0] != '@' && raw[0] != '#' && raw[0] != '$' &&
                                 asmLoad.TryFindSingleLabelFast(raw, out var lbl) &&
                                 lbl != null &&
                                 lbl.DataType == Label.DataTypeEnum.Value &&
                                 (lbl.Value.ValueType & AIValue.ValueTypeEnum.Int32) != 0)
                        {
                            evalStack[sp++] = lbl.Value.ValueInt32;
                        }
                        else
                        {
                            return false;
                        }
                    }
                    else if (tok.ValueType == AIValue.ValueTypeEnum.Operation)
                    {
                        switch (tok.ValueOperation)
                        {
                            case AIValue.OperationTypeEnum.LeftParenthesis:
                            case AIValue.OperationTypeEnum.RightParenthesis:
                                break;
                            case AIValue.OperationTypeEnum.Negation:
                            case AIValue.OperationTypeEnum.BitwiseComplement:
                                if (sp < 1) return false;
                                evalStack[sp - 1] = ~evalStack[sp - 1];
                                break;
                            case AIValue.OperationTypeEnum.PositiveSign:
                                if (sp < 1) return false;
                                break;
                            case AIValue.OperationTypeEnum.NegativeSign:
                                if (sp < 1) return false;
                                evalStack[sp - 1] = -evalStack[sp - 1];
                                break;
                            case AIValue.OperationTypeEnum.Low:
                                if (sp < 1) return false;
                                evalStack[sp - 1] = evalStack[sp - 1] & 0xFF;
                                break;
                            case AIValue.OperationTypeEnum.High:
                                if (sp < 1) return false;
                                evalStack[sp - 1] = (evalStack[sp - 1] & 0xFF00) / 256;
                                break;
                            case AIValue.OperationTypeEnum.Addition:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] += evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Subtraction:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] -= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Multiplication:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] *= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Division:
                                if (sp < 2 || evalStack[sp - 1] == 0) return false;
                                sp--;
                                evalStack[sp - 1] /= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Remainder:
                                if (sp < 2 || evalStack[sp - 1] == 0) return false;
                                sp--;
                                evalStack[sp - 1] %= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.LeftShift:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] <<= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.RightShift:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] >>= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.And:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] &= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Xor:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] ^= evalStack[sp];
                                break;
                            case AIValue.OperationTypeEnum.Or:
                                if (sp < 2) return false;
                                sp--;
                                evalStack[sp - 1] |= evalStack[sp];
                                break;
                            default:
                                return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }

                if (sp == 1)
                {
                    resultInt = evalStack[0];
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 式の文字列から演算を行う
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="value"></param>
        /// <returns></returns>
        public static AIValue Calculation(string target, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            if (!string.IsNullOrEmpty(target))
            {
                var span = target.AsSpan().Trim();
                if (!span.IsEmpty)
                {
                    // 高速パス1: 符号なし単一数値リテラル（オーバーフロー時は通常エラー処理へフォールスルー）
                    if (span[0] != '+' && span[0] != '-' &&
                        AIValue.TryParseNumberLiteral(span, out var intType, out var intVal, out var isOverflow) &&
                        !isOverflow)
                    {
                        var raw = span.Length == target.Length ? target : span.ToString();
                        return new AIValue(raw, intVal, intType);
                    }

                    // 高速パス2: 単一トークン（ラベル、$、$$、#TRUE、#FALSE 等）で例外なしに解決できるケース
                    if (IsSimpleSingleValueToken(span))
                    {
                        var raw = span.Length == target.Length ? target : span.ToString();
                        var singleVal = new AIValue(raw);
                        if (singleVal.TrySetValue(asmLoad, asmAddress, entryLabels))
                        {
                            return singleVal;
                        }
                    }
                }
            }

            return CalculationSlow(target, asmLoad, asmAddress, entryLabels);
        }

        private static readonly ConcurrentDictionary<string, AIValue[]> RpnCache = new ConcurrentDictionary<string, AIValue[]>(StringComparer.Ordinal);
        private const int MaxRpnCacheEntries = 8192;

        private static void FreezeConstantRpnTokens(AIValue[] rvpns)
        {
            for (int i = 0; i < rvpns.Length; i++)
            {
                var item = rvpns[i];
                if (item.ValueType == AIValue.ValueTypeEnum.None)
                {
                    var raw = item.OriginalValue;
                    if (raw.Length > 0 && raw[0] != '+' && raw[0] != '-' &&
                        AIValue.TryParseNumberLiteral(raw.AsSpan(), out var intType, out var intVal, out var isOverflow) &&
                        !isOverflow)
                    {
                        rvpns[i] = new AIValue(raw, intVal, intType);
                    }
                    else if (raw.Length == 5 && raw[0] == '#' && string.Equals(raw, "#TRUE", StringComparison.OrdinalIgnoreCase))
                    {
                        rvpns[i] = new AIValue(true);
                    }
                    else if (raw.Length == 6 && raw[0] == '#' && string.Equals(raw, "#FALSE", StringComparison.OrdinalIgnoreCase))
                    {
                        rvpns[i] = new AIValue(false);
                    }
                }
            }
        }

        private static AIValue CalculationSlow(string target, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            try
            {
                if (string.IsNullOrEmpty(target))
                {
                    throw new InvalidAIMathException("式が空文字です");
                }

                if (!RpnCache.TryGetValue(target, out var rvpns))
                {
                    var terms = CalculationParse(target);            // 式の分解
                    var lbmcs = CalculationLabelMacro(terms);        // .@系命令を演算子に置き換える
                    rvpns = CalculationMakeReversePolish(lbmcs);     // 逆ポーランド
                    FreezeConstantRpnTokens(rvpns);
                    if (RpnCache.Count < MaxRpnCacheEntries)
                    {
                        RpnCache.TryAdd(target, rvpns);
                    }
                }

                var value = CalculationByReversePolish(rvpns, asmLoad, asmAddress, entryLabels); // 演算
                value.SetValue(asmLoad, asmAddress, entryLabels);            // 未確定の値になる場合に値を確定させる

                return value;
            }
            catch (ErrorAssembleException)
            {
                throw;
            }
            catch (ErrorLineItemException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw AsmException.ConvertException(Error.ErrorCodeEnum.E0004, target, ex);
            }
        }

        internal static bool TryCalculation(string target, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels, out AIValue resultValue)
        {
            if (string.IsNullOrEmpty(target))
            {
                resultValue = default;
                return false;
            }

            var span = target.AsSpan().Trim();
            if (span.IsEmpty)
            {
                resultValue = default;
                return false;
            }

            if (span[0] != '+' && span[0] != '-' &&
                AIValue.TryParseNumberLiteral(span, out var intType, out var intVal, out var isOverflow))
            {
                if (isOverflow)
                {
                    resultValue = default;
                    return false;
                }
                var raw = span.Length == target.Length ? target : span.ToString();
                resultValue = new AIValue(raw, intVal, intType);
                return true;
            }

            if (IsSimpleSingleValueToken(span))
            {
                var raw = span.Length == target.Length ? target : span.ToString();
                var singleVal = new AIValue(raw);
                if (singleVal.TrySetValue(asmLoad, asmAddress, entryLabels))
                {
                    resultValue = singleVal;
                    return true;
                }
                resultValue = default;
                return false;
            }

            try
            {
                if (!RpnCache.TryGetValue(target, out var rvpns))
                {
                    if (!TryCalculationParse(target, out var terms))
                    {
                        resultValue = default;
                        return false;
                    }
                    var lbmcs = CalculationLabelMacro(terms);
                    if (!TryCalculationMakeReversePolish(lbmcs, out rvpns))
                    {
                        resultValue = default;
                        return false;
                    }
                    FreezeConstantRpnTokens(rvpns);
                    if (RpnCache.Count < MaxRpnCacheEntries)
                    {
                        RpnCache.TryAdd(target, rvpns);
                    }
                }
                if (!TryCalculationByReversePolish(rvpns, asmLoad, asmAddress, entryLabels, out var value))
                {
                    resultValue = default;
                    return false;
                }
                if (!value.TrySetValue(asmLoad, asmAddress, entryLabels))
                {
                    resultValue = default;
                    return false;
                }
                resultValue = value;
                return true;
            }
            catch
            {
                resultValue = default;
                return false;
            }
        }

        private static AIValue[] CalculationLabelMacro(AIValue[] terms)
        {
            bool hasMacro = false;
            for (int i = 0; i < terms.Length; i++)
            {
                if (terms[i].ValueType == AIValue.ValueTypeEnum.None &&
                    terms[i].OriginalValue.IndexOf(".@", StringComparison.Ordinal) >= 0)
                {
                    hasMacro = true;
                    break;
                }
            }
            if (!hasMacro)
            {
                return terms;
            }

            var result = new List<AIValue>(terms.Length + 2);
            List<AIValue> operations = null;
            foreach (var item in terms)
            {
                if (item.ValueType == AIValue.ValueTypeEnum.None)
                {
                    var labelName = item.OriginalValue;
                    var atmarkIndex = labelName.LastIndexOf(".@", StringComparison.Ordinal);
                    if (atmarkIndex >= 0 && EndsWithLabelOperator(labelName))
                    {
                        operations ??= new List<AIValue>(2);
                        operations.Clear();

                        while (atmarkIndex >= 0 && EndsWithLabelOperator(labelName))
                        {
                            var opSpan = labelName.AsSpan(atmarkIndex);
                            if (!TryMapLabelOperator(opSpan, out var mappedKey))
                            {
                                throw new Exception();
                            }
                            operations.Add(new AIValue(mappedKey, AIValue.ValueTypeEnum.Operation));
                            labelName = labelName.Substring(0, atmarkIndex);
                            atmarkIndex = labelName.LastIndexOf(".@", StringComparison.Ordinal);
                        }

                        result.AddRange(operations);
                        result.Add(new AIValue(labelName));
                        continue;
                    }
                }
                result.Add(item);
            }
            return result.ToArray();
        }

        private static bool TryCalculationParse(string value, out AIValue[] parsedTerms)
        {
            parsedTerms = default;
            var terms = new List<AIValue>(8);
            var tmpValue = value.Trim();

            while (!string.IsNullOrEmpty(tmpValue))
            {
                char c0 = tmpValue[0];
                if ((c0 == '\"' || c0 == '\'' || c0 == '@') && TryParseStringNoThrow(ref tmpValue, out var resultString, out var stringError))
                {
                    if (stringError) return false;
                    terms.Add(new AIValue(resultString));
                }
                else if (AIValue.TryParseFormula(ref tmpValue, out var resultFormula))
                {
                    terms.Add(new AIValue(resultFormula, AIValue.ValueTypeEnum.Operation));
                }
                else if (AIValue.TryParseFunction(ref tmpValue, out var resultFunction))
                {
                    terms.Add(new AIValue(resultFunction, AIValue.ValueTypeEnum.Function));
                }
                else if (c0 == '.' && AIValue.TryParseSyntaxSuger(ref tmpValue, out var resultValues))
                {
                    foreach (var resultValue in resultValues)
                    {
                        terms.Add(new AIValue(resultValue));
                    }
                }
                else if (AIValue.TryParseValue(ref tmpValue, out var resultValue))
                {
                    terms.Add(new AIValue(resultValue));
                }
                else
                {
                    return false;
                }
            }

            if (terms.Count <= 1)
            {
                parsedTerms = terms.ToArray();
                return true;
            }

            var result = new List<AIValue>(terms.Count);
            for (int index = 0; index < terms.Count; index++)
            {
                var tmpTerm = terms[index];
                if (tmpTerm.IsOperationSignOrBNumber())
                {
                    if (index == 0 || (!terms[index - 1].IsOperation(AIValue.OperationTypeEnum.RightParenthesis) &&
                                       terms[index - 1].ValueType == AIValue.ValueTypeEnum.Operation))
                    {
                        if (index >= terms.Count - 1)
                        {
                            return false;
                        }

                        if (tmpTerm.IsOperation(AIValue.OperationTypeEnum.Remainder))
                        {
                            index++;
                            var addTerm = terms[index];
                            result.Add(new AIValue(tmpTerm, addTerm));
                        }
                        else
                        {
                            tmpTerm.ChangeToSign();
                            result.Add(tmpTerm);
                        }
                        continue;
                    }
                }

                result.Add(tmpTerm);
            }

            if (!ValidateOperatorSequence(result))
            {
                return false;
            }

            parsedTerms = result.ToArray();
            return true;
        }

        private static bool ValidateOperatorSequence(List<AIValue> result)
        {
            var checkValues = result.Where(m => !m.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis) &&
                                                !m.IsOperation(AIValue.OperationTypeEnum.RightParenthesis)).ToArray();
            if (checkValues.Length < 2)
            {
                return true;
            }
            var firstOperation = checkValues.First().IsOperation();
            foreach (var item in checkValues.Skip(1))
            {
                var secondOperation = item.IsOperation();
                if (!firstOperation && !secondOperation)
                {
                    return false;
                }
                if (firstOperation && secondOperation && item.ArgumentType != AIValue.ArgumentTypeEnum.SingleArgument)
                {
                    return false;
                }
                firstOperation = secondOperation;
            }
            return true;
        }

        /// <summary>
        /// 式を分解する
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private static AIValue[] CalculationParse(string value)
        {
            // 式の分解処理
            var terms = new List<AIValue>(8);
            var tmpValue = value.Trim();

            // 数式との分離
            while (!string.IsNullOrEmpty(tmpValue))
            {
                char c0 = tmpValue[0];
                if ((c0 == '\"' || c0 == '\'' || c0 == '@') && TryParseString(ref tmpValue, out var resultString))
                {
                    terms.Add(new AIValue(resultString));
                }
                else if (AIValue.TryParseFormula(ref tmpValue, out var resultFormula))
                {
                    terms.Add(new AIValue(resultFormula, AIValue.ValueTypeEnum.Operation));
                }
                else if (AIValue.TryParseFunction(ref tmpValue, out var resultFunction))
                {
                    terms.Add(new AIValue(resultFunction, AIValue.ValueTypeEnum.Function));
                }
                else if (c0 == '.' && AIValue.TryParseSyntaxSuger(ref tmpValue, out var resultValues))
                {
                    foreach (var resultValue in resultValues)
                    {
                        terms.Add(new AIValue(resultValue));
                    }
                }    
                else if (AIValue.TryParseValue(ref tmpValue, out var resultValue))
                {
                    terms.Add(new AIValue(resultValue));
                }
                else
                {
                    throw new InvalidAIMathException("演算に使えない文字が含まれています");
                }
            }

            // 分解が小さい場合は抜ける(高速化対応)
            if (terms.Count <= 1)
            {
                return terms.ToArray();
            }

            // 符号処理
            var result = new List<AIValue>(terms.Count);
            for (int index = 0; index < terms.Count; index++)
            {
                var tmpTerm = terms[index];
                if (tmpTerm.IsOperationSignOrBNumber())
                {
                    if (index == 0 || !terms[index - 1].IsOperation(AIValue.OperationTypeEnum.RightParenthesis) &&
                                      terms[index - 1].ValueType == AIValue.ValueTypeEnum.Operation)
                    {
                        if (index >= terms.Count - 1)
                        {
                            throw new ErrorAssembleException(Error.ErrorCodeEnum.E0023, value);
                        }

                        if (tmpTerm.IsOperation(AIValue.OperationTypeEnum.Remainder))
                        {
                            index++;
                            var addTerm = terms[index];
                            result.Add(new AIValue(tmpTerm, addTerm));
                        }
                        else
                        {
                            tmpTerm.ChangeToSign();
                            result.Add(tmpTerm);
                        }
                        continue;
                    }
                }

                result.Add(tmpTerm);
            }

            // 演算子、数値が連続しているものがないか確認をする
            if (result.Count >= 2)
            {
                var checkValues = result.Where(m => !m.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis) &&
                                                    !m.IsOperation(AIValue.OperationTypeEnum.RightParenthesis)).ToArray();
                if (checkValues.Length >= 2)
                {
                    var firstOperation = checkValues.First().IsOperation();
                    foreach (var item in checkValues.Skip(1))
                    {
                        var secondOperation = item.IsOperation();
                        if (!firstOperation && !secondOperation)
                        {
                            throw new InvalidAIMathException("数値と数値の間には演算子が必要です");
                        }

                        if (firstOperation && secondOperation && item.ArgumentType != AIValue.ArgumentTypeEnum.SingleArgument)
                        {
                            throw new InvalidAIMathException("演算子が連続で指定されています。");
                        }
                        firstOperation = secondOperation;
                    }
                }
            }
            return result.ToArray();
        }

        private static bool TryParseStringNoThrow(ref string tmpValue, out string resultString, out bool hasError)
        {
            hasError = false;
            var matched = CompiledRegexPatternCharMap.Match(tmpValue);
            if (matched.Success)
            {
                var stringCheck = tmpValue;
                var checkStartIndex = 0;
                if (!string.IsNullOrEmpty(matched.Groups["charMap"].Value))
                {
                    checkStartIndex = matched.Groups["charMap"].Value.Length;
                    stringCheck = tmpValue.Substring(checkStartIndex);
                }

                if (!string.IsNullOrEmpty(matched.Groups["atSymbol"].Value))
                {
                    checkStartIndex += matched.Groups["atSymbol"].Value.Length;
                    stringCheck = tmpValue.Substring(checkStartIndex);
                }

                char quoteChar = stringCheck.StartsWith('\"') ? '\"' : stringCheck.StartsWith('\'') ? '\'' : '\0';
                if (quoteChar != '\0')
                {
                    var endIndex = tmpValue.IndexOf(quoteChar, checkStartIndex + 1);
                    var escapeIndex = tmpValue.IndexOf('\\', checkStartIndex + 1);
                    while (endIndex != -1 && escapeIndex != -1 && endIndex - 1 == escapeIndex)
                    {
                        escapeIndex = tmpValue.IndexOf('\\', endIndex + 1);
                        endIndex = tmpValue.IndexOf(quoteChar, endIndex + 1);
                    }
                    if (endIndex == -1)
                    {
                        hasError = true;
                        resultString = "";
                        return true;
                    }
                    resultString = tmpValue.Substring(0, endIndex + 1);
                    tmpValue = tmpValue.Substring(endIndex + 1).TrimStart();
                    return true;
                }
            }
            else
            {
                var matchedLabel = CompiledRegexPatternCharMapLabel.Match(tmpValue);
                if (matchedLabel.Success)
                {
                    resultString = matchedLabel.Value;
                    tmpValue = tmpValue.Substring(resultString.Length);
                    return true;
                }
            }

            resultString = "";
            return false;
        }

        private static bool TryParseString(ref string tmpValue, out string resultString)
        {
            var matched = CompiledRegexPatternCharMap.Match(tmpValue);
            if (matched.Success)
            {
                var stringCheck = tmpValue;
                var checkStartIndex = 0;
                if (!string.IsNullOrEmpty(matched.Groups["charMap"].Value))
                {
                    checkStartIndex = matched.Groups["charMap"].Value.Length;
                    stringCheck = tmpValue.Substring(checkStartIndex);
                }

                if (!string.IsNullOrEmpty(matched.Groups["atSymbol"].Value))
                {
                    checkStartIndex += matched.Groups["atSymbol"].Value.Length;
                    stringCheck = tmpValue.Substring(checkStartIndex);
                }

                // 文字列
                if (stringCheck.StartsWith('\"'))
                {
                    ParseString("\"", checkStartIndex, ref tmpValue, out resultString);
                    return true;
                }
                else if (stringCheck.StartsWith('\''))
                {
                    ParseString("'", checkStartIndex, ref tmpValue, out resultString);
                    return true;
                }
            }
            else
            {
                // ラベルを使ってのCharMap指定
                var matchedLabel = CompiledRegexPatternCharMapLabel.Match(tmpValue);
                if (matchedLabel.Success)
                {
                    resultString = matchedLabel.Value;
                    tmpValue = tmpValue.Substring(resultString.Length);
                    return true;
                }
            }

            resultString = "";
            return false;
        }

        private static void ParseString(string stringMarkChar, int checkStartIndex, ref string tmpValue, out string resultString)
        {
            var endIndex = tmpValue.IndexOf(stringMarkChar, checkStartIndex + 1);
            var escapeIndex = tmpValue.IndexOf("\\", checkStartIndex + 1);
            while (endIndex != -1 && escapeIndex != -1 && endIndex - 1 == escapeIndex)
            {
                escapeIndex = tmpValue.IndexOf("\\", endIndex + 1);
                endIndex = tmpValue.IndexOf(stringMarkChar, endIndex + 1);
            }

            if (endIndex == -1)
            {
                throw new InvalidAIStringEscapeSequenceException($"有効なエスケープシーケンスではありません。[{tmpValue}]", tmpValue);
            }

            resultString = tmpValue.Substring(0, endIndex + 1);
            tmpValue = tmpValue.Substring(endIndex + 1).TrimStart();

        }

        private static bool TryCalculationMakeReversePolish(AIValue[] terms, out AIValue[] rpnResult)
        {
            rpnResult = default;
            var result = new List<AIValue>(terms.Length);
            var formura = new Stack<AIValue>();
            bool hasTernary = false;

            foreach (var item in terms)
            {
                if (item.IsOperation())
                {
                    if (item.IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) ||
                        item.IsOperation(AIValue.OperationTypeEnum.Ternary_Question))
                    {
                        hasTernary = true;
                    }

                    while (true)
                    {
                        if (item.IsOperation(AIValue.OperationTypeEnum.RightParenthesis))
                        {
                            while (formura.Count > 0 && !formura.Peek().IsOperation(AIValue.OperationTypeEnum.LeftParenthesis))
                            {
                                result.Add(formura.Pop());
                            }
                            if (formura.Count == 0)
                            {
                                return false;
                            }
                            formura.Pop();
                            break;
                        }
                        else if (formura.Count == 0 ||
                                 item.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis) ||
                                 formura.Peek().OperationPriority > item.OperationPriority ||
                                 (formura.Peek().ArgumentType == AIValue.ArgumentTypeEnum.SingleArgument && item.ArgumentType == AIValue.ArgumentTypeEnum.SingleArgument))
                        {
                            formura.Push(item);
                            break;
                        }
                        else
                        {
                            result.Add(formura.Pop());
                        }
                    }
                }
                else
                {
                    result.Add(item);
                }
            }

            result.AddRange(formura);
            if (result.Any(m => m.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis)))
            {
                return false;
            }

            if (hasTernary && result.Count > 0)
            {
                var checkValues = result.ToArray();
                foreach (var index in Enumerable.Range(0, checkValues.Length - 1))
                {
                    if (( checkValues[index + 0].IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) && !checkValues[index + 1].IsOperation(AIValue.OperationTypeEnum.Ternary_Question)) ||
                        (!checkValues[index + 0].IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) &&  checkValues[index + 1].IsOperation(AIValue.OperationTypeEnum.Ternary_Question)))
                    {
                        return false;
                    }
                }
            }

            rpnResult = result.ToArray();
            return true;
        }

        /// <summary>
        /// 逆ポーランド記法に変換する
        /// </summary>
        /// <param name="terms"></param>
        /// <returns></returns>
        private static AIValue[] CalculationMakeReversePolish(AIValue[] terms)
        {
            var result = new List<AIValue>(terms.Length);
            var formura = new Stack<AIValue>();
            bool hasTernary = false;

            foreach (var item in terms)
            {
                if (item.IsOperation())
                {
                    if (item.IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) ||
                        item.IsOperation(AIValue.OperationTypeEnum.Ternary_Question))
                    {
                        hasTernary = true;
                    }

                    while (true)
                    {
                        if (item.IsOperation(AIValue.OperationTypeEnum.RightParenthesis))
                        {
                            while (formura.Count > 0 && !formura.Peek().IsOperation(AIValue.OperationTypeEnum.LeftParenthesis))
                            {
                                result.Add(formura.Pop());
                            }
                            if (formura.Count == 0)
                            {
                                throw new InvalidAIMathException("括弧の数が不一致です");
                            }
                            formura.Pop();
                            break;
                        }
                        else if (formura.Count == 0 || 
                                 item.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis) ||
                                 formura.Peek().OperationPriority > item.OperationPriority ||
                                 (formura.Peek().ArgumentType == AIValue.ArgumentTypeEnum.SingleArgument && item.ArgumentType == AIValue.ArgumentTypeEnum.SingleArgument))
                        {
                            formura.Push(item);
                            break;
                        }
                        else
                        {
                            result.Add(formura.Pop());
                        }
                    }
                }
                else
                {
                    result.Add(item);
                }
            }

            result.AddRange(formura);
            if (result.Any(m => m.IsOperation(AIValue.OperationTypeEnum.LeftParenthesis)))
            {
                throw new InvalidAIMathException("括弧の数が不一致です");
            }

            // 三項演算子のチェック
            if (hasTernary && result.Count > 0)
            {
                var checkValues = result.ToArray();
                foreach (var index in Enumerable.Range(0, checkValues.Length - 1))
                {
                    if (( checkValues[index + 0].IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) && !checkValues[index + 1].IsOperation(AIValue.OperationTypeEnum.Ternary_Question)) ||
                        (!checkValues[index + 0].IsOperation(AIValue.OperationTypeEnum.Ternary_Colon) &&  checkValues[index + 1].IsOperation(AIValue.OperationTypeEnum.Ternary_Question)))
                    {
                        throw new InvalidAIMathException("三項演算子の使い方が間違っています。");
                    }
                }
            }

            return result.ToArray();
        }

        private static bool TryCalculationByReversePolish(AIValue[] rpns, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels, out AIValue finalValue)
        {
            finalValue = default;
            var stack = new Stack<AIValue>();

            foreach (var item in rpns)
            {
                if (item.IsOperation())
                {
                    switch (item.ArgumentType)
                    {
                        case AIValue.ArgumentTypeEnum.None:
                            break;
                        case AIValue.ArgumentTypeEnum.SingleArgument:
                            {
                                if (stack.Count < 1) return false;
                                var firstValue = stack.Pop();
                                if (!AIValue.TryCalculation(item, firstValue, asmLoad, asmAddress, entryLabels, out var resultValue))
                                    return false;
                                stack.Push(resultValue);
                            }
                            break;
                        case AIValue.ArgumentTypeEnum.DoubleArgument:
                            {
                                if (stack.Count < 2) return false;
                                var secondPopValue = stack.Pop();
                                var firstValue = stack.Pop();
                                if (!AIValue.TryCalculation(item, firstValue, secondPopValue, asmLoad, asmAddress, entryLabels, out var resultValue))
                                    return false;
                                stack.Push(resultValue);
                            }
                            break;
                        case AIValue.ArgumentTypeEnum.TripleArgument:
                            {
                                if (stack.Count < 3) return false;
                                var thirdPopValue = stack.Pop();
                                var secondPopValue = stack.Pop();
                                var firstValue = stack.Pop();
                                if (!AIValue.TryCalculation(item, firstValue, secondPopValue, thirdPopValue, asmLoad, asmAddress, entryLabels, out var resultValue))
                                    return false;
                                stack.Push(resultValue);
                            }
                            break;
                        default:
                            return false;
                    }
                }
                else
                {
                    var pushed = item.ValueType switch
                    {
                        AIValue.ValueTypeEnum.None => new AIValue(item.OriginalValue),
                        AIValue.ValueTypeEnum.Function => new AIValue(item.OriginalValue, AIValue.ValueTypeEnum.Function),
                        _ => item,
                    };
                    stack.Push(pushed);
                }
            }

            if (stack.Count == 0)
            {
                return false;
            }

            finalValue = stack.Pop();
            return true;
        }

        /// <summary>
        /// 逆ポーランド記法から演算を行う
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="rpns"></param>
        /// <returns></returns>
        private static AIValue CalculationByReversePolish(AIValue[] rpns, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            var stack = new Stack<AIValue>();

            foreach (var item in rpns)
            {
                if (item.IsOperation())
                {
                    switch (item.ArgumentType)
                    {
                        case AIValue.ArgumentTypeEnum.None:
                            {
                                // 処理しない
                            }
                            break;
                        case AIValue.ArgumentTypeEnum.SingleArgument:
                            {
                                if (stack.Count < 1)
                                {
                                    throw new InvalidAIMathException("演算に失敗しました。");
                                }

                                var firstValue = stack.Pop();

                                var resultValue = AIValue.Calculation(item, firstValue, asmLoad, asmAddress, entryLabels);
                                stack.Push(resultValue);
                            }
                            break;
                        case AIValue.ArgumentTypeEnum.DoubleArgument:
                            {
                                if (stack.Count < 2)
                                {
                                    throw new InvalidAIMathException("演算に失敗しました。");
                                }
                                var secondPopValue = stack.Pop();
                                var firstValue = stack.Pop();

                                var resultValue = AIValue.Calculation(item, firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                                stack.Push(resultValue);
                            }
                            break;
                        case AIValue.ArgumentTypeEnum.TripleArgument:
                            {
                                if (stack.Count < 3)
                                {
                                    throw new InvalidAIMathException("演算に失敗しました。");
                                }
                                var thirdPopValue = stack.Pop();
                                var secondPopValue = stack.Pop();
                                var firstValue = stack.Pop();

                                var resultValue = AIValue.Calculation(item, firstValue, secondPopValue, thirdPopValue, asmLoad, asmAddress, entryLabels);
                                stack.Push(resultValue);
                            }
                            break;
                        default:
                            throw new InvalidOperationException();
                    }
                }
                else
                {
                    var pushed = item.ValueType switch
                    {
                        AIValue.ValueTypeEnum.None => new AIValue(item.OriginalValue),
                        AIValue.ValueTypeEnum.Function => new AIValue(item.OriginalValue, AIValue.ValueTypeEnum.Function),
                        _ => item,
                    };
                    stack.Push(pushed);
                }
            }

            return stack.Pop();
        }

    }
}
