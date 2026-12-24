﻿using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AILZ80ASM.AILight
{
    public partial class AIValue
    {
        private enum MacroValueEnum
        {
            None,
            High,
            Low,
            Exists,
            Text,
            Forward,
            Backward,
            Near,
            Far,
        }

        [Flags]
        public enum ValueTypeEnum
        {
            None,
            Int32 = 1,
            Bool = 2,
            Char = 4,
            String = 8,
            Bytes = 16,
            Operation = 32,
            Function = 64,
        }

        public enum ValueInt32TypeEnum
        {
            None,
            Hex,
            Oct,
            Dec,
            Bin,
        }

        public enum OperationTypeEnum
        {
            None,
            LeftParenthesis,    // (
            RightParenthesis,   // )
            PositiveSign,       // +
            NegativeSign,       // -
            Addition,           // +
            Subtraction,        // -
            Negation,           // !
            BitwiseComplement,  // ~
            Low,                // low
            High,               // high
            Exists,             // exists
            Text,               // text
            Forward,            // Forward
            Backward,           // Backward
            Near,               // Near
            Far,                // Far
            Multiplication,     // *
            Division,           // /
            Remainder,          // %
            LeftShift,          // <<
            RightShift,         // >>
            Less,               // <
            Greater,            // >
            LessEqual,          // <=
            GreaterEqual,       // >=
            Equal,              // ==
            NotEqual,           // !=
            And,                // &
            Xor,                // ^
            Or,                 // |
            ConditionalAnd,     // &&
            ConditionalOr,      // ||
            Ternary_Colon,      // :
            Ternary_Question,   // ?
        }

        public enum ArgumentTypeEnum
        {
            None,
            SingleArgument,     // 引数 1
            DoubleArgument,     // 引数 2
            TripleArgument,     // 引数 3
        }

        private static readonly Dictionary<string, OperationTypeEnum> OperationTypeTable = new(StringComparer.OrdinalIgnoreCase)
        {
            ["("] =        OperationTypeEnum.LeftParenthesis,
            [")"] =        OperationTypeEnum.RightParenthesis,
            ["!"] =        OperationTypeEnum.Negation,
            ["~"] =        OperationTypeEnum.BitwiseComplement,
            //["+"] =      OperationTypeEnum.PositiveSign,
            //["-"] =      OperationTypeEnum.NegativeSign,
            ["low"] =      OperationTypeEnum.Low,
            ["high"] =     OperationTypeEnum.High,
            ["exists"] =   OperationTypeEnum.Exists,
            ["text"] =     OperationTypeEnum.Text,
            ["forward"] =  OperationTypeEnum.Forward,
            ["backward"] = OperationTypeEnum.Backward,
            ["near"] =     OperationTypeEnum.Near,
            ["far"] =      OperationTypeEnum.Far,
            ["*"] =        OperationTypeEnum.Multiplication,
            ["/"] =        OperationTypeEnum.Division,
            ["%"] =        OperationTypeEnum.Remainder,
            ["+"] =        OperationTypeEnum.Addition,
            ["-"] =        OperationTypeEnum.Subtraction,
            ["<<"] =       OperationTypeEnum.LeftShift,
            [">>"] =       OperationTypeEnum.RightShift,
            ["<"] =        OperationTypeEnum.Less,
            [">"] =        OperationTypeEnum.Greater,
            ["<="] =       OperationTypeEnum.LessEqual,
            [">="] =       OperationTypeEnum.GreaterEqual,
            ["=="] =       OperationTypeEnum.Equal,
            ["!="] =       OperationTypeEnum.NotEqual,
            ["&"] =        OperationTypeEnum.And,
            ["^"] =        OperationTypeEnum.Xor,
            ["|"] =        OperationTypeEnum.Or,
            ["&&"] =       OperationTypeEnum.ConditionalAnd,
            ["||"] =       OperationTypeEnum.ConditionalOr,
            ["?"] =        OperationTypeEnum.Ternary_Question,
            [":"] =        OperationTypeEnum.Ternary_Colon,
        };

        private static readonly Dictionary<OperationTypeEnum, int> FormulaPriority = new()
        {
            [OperationTypeEnum.RightParenthesis] = 1,   // )
            [OperationTypeEnum.Negation] = 3,           // !
            [OperationTypeEnum.BitwiseComplement] = 3,  // ~ 単項演算子
            [OperationTypeEnum.PositiveSign] = 3,       // + 単項演算子
            [OperationTypeEnum.NegativeSign] = 3,       // - 単項演算子
            [OperationTypeEnum.Low] = 2,                // low
            [OperationTypeEnum.High] = 2,               // high
            [OperationTypeEnum.Exists] = 2,             // exists
            [OperationTypeEnum.Text] = 2,               // text
            [OperationTypeEnum.Forward] = 2,            // forward
            [OperationTypeEnum.Backward] = 2,           // backward
            [OperationTypeEnum.Near] = 2,               // near
            [OperationTypeEnum.Far] = 2,                // far
            [OperationTypeEnum.Multiplication] = 4,     // *
            [OperationTypeEnum.Division] = 4,           // /
            [OperationTypeEnum.Remainder] = 4,          // %
            [OperationTypeEnum.Addition] = 5,               // +
            [OperationTypeEnum.Subtraction] = 5,              // -
            [OperationTypeEnum.LeftShift] = 6,          // <<
            [OperationTypeEnum.RightShift] = 6,         // >>
            [OperationTypeEnum.Less] = 7,               // <
            [OperationTypeEnum.Greater] = 7,            // >
            [OperationTypeEnum.LessEqual] = 7,          // <=
            [OperationTypeEnum.GreaterEqual] = 7,       // >=
            [OperationTypeEnum.Equal] = 8,              // ==
            [OperationTypeEnum.NotEqual] = 8,           // !=
            [OperationTypeEnum.And] = 9,                // &
            [OperationTypeEnum.Xor] = 10,                // ^
            [OperationTypeEnum.Or] = 11,                // |
            [OperationTypeEnum.ConditionalAnd] = 12,    // &&
            [OperationTypeEnum.ConditionalOr] = 13,     // ||
            [OperationTypeEnum.Ternary_Question] = 15,  // ?
            [OperationTypeEnum.Ternary_Colon] = 14,     // :
            [OperationTypeEnum.LeftParenthesis] = 16,   // (
        };

        private static readonly Dictionary<OperationTypeEnum, ArgumentTypeEnum> OperationArgumentType = new()
        {
            [OperationTypeEnum.RightParenthesis] = ArgumentTypeEnum.None,               // )
            [OperationTypeEnum.Negation] = ArgumentTypeEnum.SingleArgument,             // !
            [OperationTypeEnum.BitwiseComplement] = ArgumentTypeEnum.SingleArgument,    // ~ 単項演算子
            [OperationTypeEnum.PositiveSign] = ArgumentTypeEnum.SingleArgument,         // + 単項演算子
            [OperationTypeEnum.NegativeSign] = ArgumentTypeEnum.SingleArgument,         // - 単項演算子
            [OperationTypeEnum.Low] = ArgumentTypeEnum.SingleArgument,                  // low
            [OperationTypeEnum.High] = ArgumentTypeEnum.SingleArgument,                 // high
            [OperationTypeEnum.Exists] = ArgumentTypeEnum.SingleArgument,               // exists
            [OperationTypeEnum.Text] = ArgumentTypeEnum.SingleArgument,                 // text
            [OperationTypeEnum.Forward] = ArgumentTypeEnum.SingleArgument,              // forward
            [OperationTypeEnum.Backward] = ArgumentTypeEnum.SingleArgument,             // backward
            [OperationTypeEnum.Near] = ArgumentTypeEnum.SingleArgument,                 // near
            [OperationTypeEnum.Far] = ArgumentTypeEnum.SingleArgument,                  // far
            [OperationTypeEnum.Multiplication] = ArgumentTypeEnum.DoubleArgument,       // *
            [OperationTypeEnum.Division] = ArgumentTypeEnum.DoubleArgument,             // /
            [OperationTypeEnum.Remainder] = ArgumentTypeEnum.DoubleArgument,            // %
            [OperationTypeEnum.Addition] = ArgumentTypeEnum.DoubleArgument,             // +
            [OperationTypeEnum.Subtraction] = ArgumentTypeEnum.DoubleArgument,          // -
            [OperationTypeEnum.LeftShift] = ArgumentTypeEnum.DoubleArgument,            // <<
            [OperationTypeEnum.RightShift] = ArgumentTypeEnum.DoubleArgument,           // >>
            [OperationTypeEnum.Less] = ArgumentTypeEnum.DoubleArgument,                 // <
            [OperationTypeEnum.Greater] = ArgumentTypeEnum.DoubleArgument,              // >
            [OperationTypeEnum.LessEqual] = ArgumentTypeEnum.DoubleArgument,            // <=
            [OperationTypeEnum.GreaterEqual] = ArgumentTypeEnum.DoubleArgument,         // >=
            [OperationTypeEnum.Equal] = ArgumentTypeEnum.DoubleArgument,                // ==
            [OperationTypeEnum.NotEqual] = ArgumentTypeEnum.DoubleArgument,             // !=
            [OperationTypeEnum.And] = ArgumentTypeEnum.DoubleArgument,                  // &
            [OperationTypeEnum.Xor] = ArgumentTypeEnum.DoubleArgument,                  // ^
            [OperationTypeEnum.Or] = ArgumentTypeEnum.DoubleArgument,                   // |
            [OperationTypeEnum.ConditionalAnd] = ArgumentTypeEnum.DoubleArgument,       // &&
            [OperationTypeEnum.ConditionalOr] = ArgumentTypeEnum.DoubleArgument,        // ||
            [OperationTypeEnum.Ternary_Question] = ArgumentTypeEnum.TripleArgument,     // ?
            [OperationTypeEnum.Ternary_Colon] = ArgumentTypeEnum.None,                  // :
            [OperationTypeEnum.LeftParenthesis] = ArgumentTypeEnum.None,                // (
        };

        /// <summary>
        /// オペレーション判別用
        /// </summary>
        private static readonly string[] OperationKeys = OperationTypeTable.Keys.OrderByDescending(m => m.Length).ToArray();

        /// <summary>
        /// オペレーション判別用（文字列のみ）
        /// </summary>
        private static readonly string[] WordOperationKeys = OperationTypeTable.Keys.Where(m => char.IsLetter(m[0])).OrderByDescending(m => m.Length).ToArray();

        /// <summary>
        /// オペレーション判別用（記号のみ）
        /// </summary>
        private static readonly string[] SymbolOperationKeys = OperationTypeTable.Keys.Where(m => !char.IsLetter(m[0])).OrderByDescending(m => m.Length).ToArray();

        /// <summary>
        /// オペレーション判別・正規表現用
        /// </summary>
        private static readonly string OperationKeysString = string.Join("|", OperationKeys.Select(m => Regex.Escape(m)));

        /// <summary>
        /// オペレーション判別・正規表現用（文字列のみ）
        /// </summary>
        private static readonly string WordOperationKeysString = string.Join("|", WordOperationKeys.Select(m => Regex.Escape(m)));

        /// <summary>
        /// オペレーション判別・正規表現用（記号のみ）
        /// </summary>
        private static readonly string SymbolOperationKeysString = string.Join("|", SymbolOperationKeys.Select(m => Regex.Escape(m)));

        /// <summary>
        /// オペレーション判別・正規表現用
        /// </summary>
        private static readonly string RegexPatternOperation = $"^(?<operation>({OperationKeysString}))";
        private static readonly Lazy<Regex> _lazyCompiledRegexPatternOperation = new(() => new Regex(RegexPatternOperation, RegexOptions.IgnoreCase));
        private static Regex CompiledRegexPatternOperation => _lazyCompiledRegexPatternOperation.Value;

        /// <summary>
        /// オペレーション判別・正規表現用（文字列のみ）
        /// </summary>
        private static readonly string RegexPatternWordOperation = $"^(?<operation>({WordOperationKeysString}))";
        private static readonly Lazy<Regex> _lazyCompiledRegexPatternWordOperation = new(() => new Regex(RegexPatternWordOperation, RegexOptions.IgnoreCase));
        private static Regex CompiledRegexPatternWordOperation => _lazyCompiledRegexPatternWordOperation.Value;

        /// <summary>
        /// オペレーション判別・正規表現用（記号のみ）
        /// </summary>
        private static readonly string RegexPatternSymbolOperation = $"^(?<operation>({SymbolOperationKeysString}))";
        private static readonly Lazy<Regex> _lazyCompiledRegexPatternSymbolOperation = new(() => new Regex(RegexPatternSymbolOperation, RegexOptions.IgnoreCase));
        private static Regex CompiledRegexPatternSymbolOperation => _lazyCompiledRegexPatternSymbolOperation.Value;

        /// <summary>
        /// オペレーション判別・正規表現用（文字列・記号）
        /// </summary>
        private static readonly string RegexPatternWordOperationSymbolOperation = $"{RegexPatternWordOperation}($|\\s+|{SymbolOperationKeysString})";
        private static readonly Lazy<Regex> _lazyCompiledRegexPatternWordOperationSymbolOperation = new(() => new Regex(RegexPatternWordOperationSymbolOperation, RegexOptions.IgnoreCase));
        private static Regex CompiledRegexPatternWordOperationSymbolOperation => _lazyCompiledRegexPatternWordOperationSymbolOperation.Value;

        private const string RegexPatternHexadecimal_HD = @"^\$(?<value>([0-9A-Fa-f]+))$";
        [GeneratedRegex(RegexPatternHexadecimal_HD, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternHexadecimal_HD();
        private static Regex CompiledRegexPatternHexadecimal_HD => GeneratedRegexPatternHexadecimal_HD();

        private const string RegexPatternHexadecimal_HX = @"^0x(?<value>([0-9A-Fa-f]+))$";
        [GeneratedRegex(RegexPatternHexadecimal_HX, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternHexadecimal_HX();
        private static Regex CompiledRegexPatternHexadecimal_HX => GeneratedRegexPatternHexadecimal_HX();

        private const string RegexPatternHexadecimal_TH = @"^(?<value>([0-9A-Fa-f]+))H$";
        [GeneratedRegex(RegexPatternHexadecimal_TH, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternHexadecimal_TH();
        private static Regex CompiledRegexPatternHexadecimal_TH => GeneratedRegexPatternHexadecimal_TH();

        private const string RegexPatternOctal_HO = @"^0o(?<value>([0-7]+))$";
        [GeneratedRegex(RegexPatternOctal_HO, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternOctal_HO();
        private static Regex CompiledRegexPatternOctal_HO => GeneratedRegexPatternOctal_HO();
        private const string RegexPatternOctal_TO = @"^(?<value>([0-7]+))O$";
        [GeneratedRegex(RegexPatternOctal_TO, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternOctal_TO();
        private static Regex CompiledRegexPatternOctal_TO => GeneratedRegexPatternOctal_TO();
        private const string RegexPatternBinaryNumber_HB = @"^0b(?<value>([01_]+))$";
        [GeneratedRegex(RegexPatternBinaryNumber_HB, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternBinaryNumber_HB();
        private static Regex CompiledRegexPatternBinaryNumber_HB => GeneratedRegexPatternBinaryNumber_HB();
        private const string RegexPatternBinaryNumber_TB = @"^(?<value>([01_]+))B$";
        [GeneratedRegex(RegexPatternBinaryNumber_TB, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternBinaryNumber_TB();
        private static Regex CompiledRegexPatternBinaryNumber_TB => GeneratedRegexPatternBinaryNumber_TB();
        private const string RegexPatternBinaryNumber_HP = @"^%(?<value>([01_]+))$";
        [GeneratedRegex(RegexPatternBinaryNumber_HP, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternBinaryNumber_HP();
        private static Regex CompiledRegexPatternBinaryNumber_HP => GeneratedRegexPatternBinaryNumber_HP();
        private const string RegexPatternDigit_N = @"^(?<value>(\+|\-|)(\d+))$";
        [GeneratedRegex(RegexPatternDigit_N, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternDigit_N();
        private static Regex CompiledRegexPatternDigit_N => GeneratedRegexPatternDigit_N();
        private const string RegexPatternDigit_D = @"^(?<value>(\+|\-|)(\d+))D$";
        [GeneratedRegex(RegexPatternDigit_D, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternDigit_D();
        private static Regex CompiledRegexPatternDigit_D => GeneratedRegexPatternDigit_D();
        private const string RegexPatternValue = @"^(?<value>[0-9a-zA-Z_\$#@\.]+)";
        [GeneratedRegex(RegexPatternValue, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternValue();
        private static Regex CompiledRegexPatternValue => GeneratedRegexPatternValue();
        private const string RegexPatternFunction = @"^(?<function>[0-9a-zA-Z_]+\s*\()";
        [GeneratedRegex(RegexPatternFunction, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternFunction();
        private static Regex CompiledRegexPatternFunction => GeneratedRegexPatternFunction();
        private const string RegexPatternFunctionWithNamespace = @"^(?<function>[0-9a-zA-Z_]+\.[0-9a-zA-Z_]+\s*\()";
        [GeneratedRegex(RegexPatternFunctionWithNamespace, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternFunctionWithNamespace();
        private static Regex CompiledRegexPatternFunctionWithNamespace => GeneratedRegexPatternFunctionWithNamespace();
        private const string RegexPatternSyntaxSuger_AL = @"^\.@@(?<direction>(B|F))";
        [GeneratedRegex(RegexPatternSyntaxSuger_AL, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternSyntaxSuger_AL();
        private static Regex CompiledRegexPatternSyntaxSuger_AL => GeneratedRegexPatternSyntaxSuger_AL();

        private string _value = "";
        private string Value
        {
            get => _value ??= FormatInt32Value(ValueInt32, ValueInt32Type);
            set => _value = value;
        }
        internal int ValueInt32 { get; private set; } = default(int);
        internal bool ValueBool { get; private set; } = default(bool);
        internal string ValueString { get; private set; } = default(string);
        private string ValueCharMap { get; set; } = default(string);
        internal byte[] ValueBytes { get; private set; } = default(byte[]);
        internal OperationTypeEnum ValueOperation { get; private set; } = OperationTypeEnum.None;

        private static string FormatInt32Value(int value, ValueInt32TypeEnum valueInt32Type)
        {
            return valueInt32Type switch
            {
                ValueInt32TypeEnum.Dec => value.ToString(),
                ValueInt32TypeEnum.Hex => $"${value:X4}",
                ValueInt32TypeEnum.Oct => $"{Convert.ToString(value, 8)}o",
                ValueInt32TypeEnum.Bin => $"%{Convert.ToString(value, 2)}",
                _ => value.ToString(),
            };
        }

        /// <summary>
        /// 演算順位
        /// </summary>
        public int OperationPriority => FormulaPriority[ValueOperation];
        public ArgumentTypeEnum ArgumentType => OperationArgumentType[ValueOperation];
        public ValueTypeEnum ValueType { get; set; } = ValueTypeEnum.None;
        public ValueInt32TypeEnum ValueInt32Type { get; set; } = ValueInt32TypeEnum.None;

        public AIValue(string value)
            : this(value, ValueTypeEnum.None)
        {
        }

        public AIValue(string value, ValueTypeEnum valueType)
        {
            ValueType = valueType;
            _value = value;
            if ((valueType & ValueTypeEnum.Int32) != 0)
            {
                ValueInt32 = Convert.ToInt32(value);
            }
            if ((valueType & ValueTypeEnum.Operation) != 0)
            {
                ValueOperation = OperationTypeTable[value];
            }
            if ((valueType & (ValueTypeEnum.Char | ValueTypeEnum.String)) != 0)
            {
                ValueString = value;
            }

            switch (valueType)
            {
                case ValueTypeEnum.None:
                case ValueTypeEnum.Int32:
                case ValueTypeEnum.Operation:
                case ValueTypeEnum.Char:
                case ValueTypeEnum.String:
                case ValueTypeEnum.Function:
                    break;
                default:
                    throw new NotImplementedException();
            }
        }

        internal AIValue(OperationTypeEnum operationType, string symbol)
        {
            ValueType = ValueTypeEnum.Operation;
            ValueOperation = operationType;
            _value = symbol;
        }

        internal static bool TryMatchSymbolOperation(ReadOnlySpan<char> target, out string symbol, out OperationTypeEnum opType)
        {
            if (target.IsEmpty)
            {
                symbol = "";
                opType = OperationTypeEnum.None;
                return false;
            }

            char c0 = target[0];
            char c1 = target.Length > 1 ? target[1] : '\0';
            switch (c0)
            {
                case '(': symbol = "("; opType = OperationTypeEnum.LeftParenthesis; return true;
                case ')': symbol = ")"; opType = OperationTypeEnum.RightParenthesis; return true;
                case '~': symbol = "~"; opType = OperationTypeEnum.BitwiseComplement; return true;
                case '*': symbol = "*"; opType = OperationTypeEnum.Multiplication; return true;
                case '/': symbol = "/"; opType = OperationTypeEnum.Division; return true;
                case '%': symbol = "%"; opType = OperationTypeEnum.Remainder; return true;
                case '+': symbol = "+"; opType = OperationTypeEnum.Addition; return true;
                case '-': symbol = "-"; opType = OperationTypeEnum.Subtraction; return true;
                case '^': symbol = "^"; opType = OperationTypeEnum.Xor; return true;
                case '?': symbol = "?"; opType = OperationTypeEnum.Ternary_Question; return true;
                case ':': symbol = ":"; opType = OperationTypeEnum.Ternary_Colon; return true;
                case '!':
                    if (c1 == '=') { symbol = "!="; opType = OperationTypeEnum.NotEqual; return true; }
                    symbol = "!"; opType = OperationTypeEnum.Negation; return true;
                case '<':
                    if (c1 == '<') { symbol = "<<"; opType = OperationTypeEnum.LeftShift; return true; }
                    if (c1 == '=') { symbol = "<="; opType = OperationTypeEnum.LessEqual; return true; }
                    symbol = "<"; opType = OperationTypeEnum.Less; return true;
                case '>':
                    if (c1 == '>') { symbol = ">>"; opType = OperationTypeEnum.RightShift; return true; }
                    if (c1 == '=') { symbol = ">="; opType = OperationTypeEnum.GreaterEqual; return true; }
                    symbol = ">"; opType = OperationTypeEnum.Greater; return true;
                case '=':
                    if (c1 == '=') { symbol = "=="; opType = OperationTypeEnum.Equal; return true; }
                    break;
                case '&':
                    if (c1 == '&') { symbol = "&&"; opType = OperationTypeEnum.ConditionalAnd; return true; }
                    symbol = "&"; opType = OperationTypeEnum.And; return true;
                case '|':
                    if (c1 == '|') { symbol = "||"; opType = OperationTypeEnum.ConditionalOr; return true; }
                    symbol = "|"; opType = OperationTypeEnum.Or; return true;
            }

            symbol = "";
            opType = OperationTypeEnum.None;
            return false;
        }

        internal static bool IsWordOperationStartChar(char ch)
        {
            switch (ch)
            {
                case 'l': case 'L': // low
                case 'h': case 'H': // high
                case 'e': case 'E': // exists
                case 't': case 'T': // text
                case 'f': case 'F': // forward, far
                case 'b': case 'B': // backward
                case 'n': case 'N': // near
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 演算子を抜き出す
        /// </summary>
        /// <param name="target"></param>
        /// <param name="resultFormula"></param>
        /// <returns></returns>
        public static bool TryParseFormula(ref string target, out string resultFormula)
        {
            if (TryMatchSymbolOperation(target.AsSpan(), out var symbol, out _))
            {
                resultFormula = symbol;
                target = target.Substring(symbol.Length).TrimStart();
                return true;
            }

            if (target.Length == 0 || !IsWordOperationStartChar(target[0]))
            {
                resultFormula = "";
                return false;
            }

            // 文字列演算子のチェック
            if (!CompiledRegexPatternWordOperation.IsMatch(target))
            {
                resultFormula = "";
                return false;
            }

            var localTarget = target;
            resultFormula = "";

            // この文字の次の演算子を調べる
            var matchWord = CompiledRegexPatternWordOperationSymbolOperation.Match(localTarget);
            if (matchWord.Success)
            {
                // 次の演算子を調査する
                var key = matchWord.Groups["operation"].Value;
                var nextTarget = localTarget.Substring(key.Length).TrimStart();
                
                if (!string.IsNullOrEmpty(nextTarget))
                {
                    if (TryMatchSymbolOperation(nextTarget.AsSpan(), out _, out var operationType))
                    {
                        var operationArgument = OperationArgumentType[operationType];
                        if (operationType == OperationTypeEnum.Addition ||
                            operationType == OperationTypeEnum.Subtraction)
                        {
                            operationArgument = ArgumentTypeEnum.SingleArgument;
                        }

                        switch (operationArgument)
                        {
                            case ArgumentTypeEnum.None:
                            case ArgumentTypeEnum.SingleArgument:
                                // 文字の演算子が使える事を判別した
                                resultFormula = key;
                                target = localTarget.Substring(key.Length).TrimStart();
                                return true;
                            case ArgumentTypeEnum.DoubleArgument:
                            case ArgumentTypeEnum.TripleArgument:
                            default:
                                return false;
                        }
                    }
                    // 文字の演算子が使える事を判別した
                    resultFormula = key;
                    target = localTarget.Substring(key.Length).TrimStart();
                    return true;
                }
                return false;
            }
            
            return false;
        }

        /// <summary>
        /// Functionを抜き出す
        /// </summary>
        /// <param name="target"></param>
        /// <param name="resultFunction"></param>
        /// <returns></returns>
        /// <exception cref="InvalidAIMathException"></exception>
        public static bool TryParseFunction(ref string target, out string resultFunction)
        {
            if (target.Length < 3)
            {
                resultFunction = "";
                return false;
            }

            char c0 = target[0];
            if (!((c0 >= 'a' && c0 <= 'z') || (c0 >= 'A' && c0 <= 'Z') || (c0 >= '0' && c0 <= '9') || c0 == '_') ||
                target.IndexOf('(') <= 0)
            {
                resultFunction = "";
                return false;
            }

            var functionName = default(string);

            var matched = CompiledRegexPatternFunction.Match(target);
            if (matched.Success)
            {
                functionName = matched.Groups["function"].Value;
            }
            var matchedWithNamespace = CompiledRegexPatternFunctionWithNamespace.Match(target);
            if (matchedWithNamespace.Success)
            {
                functionName = matchedWithNamespace.Groups["function"].Value;
            }

            if (!string.IsNullOrEmpty(functionName))
            {
                var localTarget = target;

                var function = functionName;
                var targetIndex = function.Length;
                var startIndex = AIString.IndexOfAnySkipString(localTarget, '(', targetIndex);
                var endIndex = AIString.IndexOfAnySkipString(localTarget, ')', targetIndex);
                var counter = 1;
                while (endIndex != -1)
                {
                    if (startIndex != -1 && startIndex < endIndex)
                    {
                        counter++;
                        startIndex = AIString.IndexOfAnySkipString(localTarget, '(', startIndex + 1);
                    }
                    else
                    {
                        counter--;
                        if (counter == 0)
                        {
                            break;
                        }
                        endIndex = AIString.IndexOfAnySkipString(localTarget, ')', endIndex + 1);
                    }
                }

                if (endIndex == -1)
                {
                    throw new InvalidAIMathException("閉じ括弧が見つかりませんでした。");
                }

                if (counter != 0)
                {
                    throw new InvalidAIMathException("括弧の数が一致しませんでした。");
                }

                target = localTarget.Substring(endIndex + 1).TrimStart();
                resultFunction = localTarget.Substring(0, endIndex + 1);
                return true;
            }

            resultFunction = "";
            return false;
        }

        /// <summary>
        /// 値を抜き出す
        /// </summary>
        /// <param name="target"></param>
        /// <param name="resultValue"></param>
        /// <returns></returns>
        public static bool TryParseSyntaxSuger(ref string target, out string[] resultValues)
        {
            if (target.Length >= 4 && target[0] == '.' && target[1] == '@' && target[2] == '@')
            {
                switch (target[3])
                {
                    case 'B':
                        target = target.Substring(4).TrimStart();
                        resultValues = new[] { ".@@.@B" };
                        return true;
                    case 'F':
                        target = target.Substring(4).TrimStart();
                        resultValues = new[] { ".@@.@F" };
                        return true;
                }
            }
            resultValues = default(string[]);
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsValueTokenChar(char ch)
        {
            return (ch >= 'a' && ch <= 'z') ||
                   (ch >= 'A' && ch <= 'Z') ||
                   (ch >= '0' && ch <= '9') ||
                   ch == '_' || ch == '$' || ch == '#' || ch == '@' || ch == '.';
        }

        /// <summary>
        /// 値を抜き出す
        /// </summary>
        /// <param name="target"></param>
        /// <param name="resultValue"></param>
        /// <returns></returns>
        public static bool TryParseValue(ref string target, out string resultValue)
        {
            int i = 0;
            int len = target.Length;
            while (i < len && IsValueTokenChar(target[i]))
            {
                i++;
            }
            if (i > 0)
            {
                resultValue = target.Substring(0, i);
                target = target.Substring(i).TrimStart();
                return true;
            }

            resultValue = "";
            return false;
        }

        /// <summary>
        /// Bool型
        /// </summary>
        /// <param name="value"></param>
        public AIValue(bool value)
        {
            ValueType = ValueTypeEnum.Bool;
            _value = value ? "True" : "False";
            ValueBool = value;
        }

        /// <summary>
        /// Int型
        /// </summary>
        /// <param name="value"></param>
        public AIValue(int value)
            : this(value, ValueInt32TypeEnum.Dec)
        {
        }

        public AIValue(int value, ValueInt32TypeEnum valueInt32Type)
        {
            ValueType = ValueTypeEnum.Int32;
            ValueInt32Type = valueInt32Type;
            _value = null;
            ValueInt32 = value;
        }

        internal AIValue(string rawValue, int value, ValueInt32TypeEnum valueInt32Type)
        {
            ValueType = ValueTypeEnum.Int32;
            ValueInt32Type = valueInt32Type;
            _value = rawValue;
            ValueInt32 = value;
        }

        public AIValue(char value)
        {
            ValueType = ValueTypeEnum.Char;
            _value = value.ToString();
            ValueString = _value;
        }

        public AIValue(AIValue value1, AIValue value2)
            : this(value1.Value + value2.Value)
        { 
        }

        public bool TryParse<T>(out T resultValue)
            where T : struct
        {
            return TryConvertTo(out resultValue);
        }

        internal bool TryConvertTo<T>(out T resultValue)
        {
            if (typeof(T) == typeof(int))
            {
                if ((ValueType & ValueTypeEnum.Int32) != 0)
                {
                    int v = ValueInt32;
                    resultValue = Unsafe.As<int, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(UInt32))
            {
                if ((ValueType & ValueTypeEnum.Int32) != 0)
                {
                    UInt32 v = (UInt32)ValueInt32;
                    resultValue = Unsafe.As<UInt32, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(UInt16))
            {
                if ((ValueType & ValueTypeEnum.Int32) != 0 &&
                    ValueInt32 >= -65536 && ValueInt32 <= UInt16.MaxValue)
                {
                    UInt16 v = (UInt16)ValueInt32;
                    resultValue = Unsafe.As<UInt16, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(byte))
            {
                if ((ValueType & ValueTypeEnum.Int32) != 0 &&
                    ValueInt32 >= -256 && ValueInt32 <= byte.MaxValue)
                {
                    byte v = (byte)ValueInt32;
                    resultValue = Unsafe.As<byte, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(bool))
            {
                if ((ValueType & ValueTypeEnum.Bool) != 0)
                {
                    bool v = ValueBool;
                    resultValue = Unsafe.As<bool, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(string))
            {
                if ((ValueType & ValueTypeEnum.String) != 0)
                {
                    string v = ValueString;
                    resultValue = Unsafe.As<string, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(char))
            {
                if ((ValueType & ValueTypeEnum.Char) != 0 && ValueString.Length == 1)
                {
                    char v = ValueString[0];
                    resultValue = Unsafe.As<char, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(byte[]))
            {
                if ((ValueType & ValueTypeEnum.Bytes) != 0)
                {
                    byte[] v = ValueBytes;
                    resultValue = Unsafe.As<byte[], T>(ref v);
                    return true;
                }
                if ((ValueType & ValueTypeEnum.Int32) != 0)
                {
                    byte[] v = new[] { (byte)ValueInt32 };
                    resultValue = Unsafe.As<byte[], T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(UInt16[]))
            {
                if ((ValueType & ValueTypeEnum.Bytes) != 0)
                {
                    var arr = ValueBytes.Select(m => (UInt16)m).ToArray();
                    resultValue = Unsafe.As<UInt16[], T>(ref arr);
                    return true;
                }
                if ((ValueType & ValueTypeEnum.Int32) != 0)
                {
                    UInt16[] v = new[] { (UInt16)ValueInt32 };
                    resultValue = Unsafe.As<UInt16[], T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }
            if (typeof(T) == typeof(object))
            {
                if ((ValueType & ValueTypeEnum.Int32) != 0)
                {
                    object v = ValueInt32;
                    resultValue = Unsafe.As<object, T>(ref v);
                    return true;
                }
                if ((ValueType & ValueTypeEnum.Bytes) != 0)
                {
                    object v = string.Join(',', ValueBytes.Select(m => $"{m:X2}"));
                    resultValue = Unsafe.As<object, T>(ref v);
                    return true;
                }
                if ((ValueType & ValueTypeEnum.String) != 0)
                {
                    object v = ValueString;
                    resultValue = Unsafe.As<object, T>(ref v);
                    return true;
                }
                if ((ValueType & ValueTypeEnum.Bool) != 0)
                {
                    object v = ValueBool ? "#TRUE" : "#FALSE";
                    resultValue = Unsafe.As<object, T>(ref v);
                    return true;
                }
                resultValue = default;
                return false;
            }

            resultValue = default;
            return false;
        }

        public string OriginalValue => Value;

        public T ConvertTo<T>()
        {
            if (TryConvertTo<T>(out var result))
            {
                return result;
            }

            return ThrowConvertToError<T>();
        }

        private T ThrowConvertToError<T>()
        {
            string message;
            if (typeof(T) == typeof(int)) message = "int型に変換できません。";
            else if (typeof(T) == typeof(UInt32)) message = "32ビット数値型に変換できません。";
            else if (typeof(T) == typeof(UInt16)) message = "16ビット数値型に変換できません。";
            else if (typeof(T) == typeof(byte)) message = "8ビット数値型に変換できません。";
            else if (typeof(T) == typeof(bool)) message = "Bool型に変換できません。";
            else if (typeof(T) == typeof(string)) message = "String型に変換できません。";
            else if (typeof(T) == typeof(char)) message = "Char型に変換できません。";
            else if (typeof(T) == typeof(byte[])) message = "8ビット数値型の配列に変換できません。";
            else if (typeof(T) == typeof(UInt16[])) message = "16ビット数値型の配列に変換できません。";
            else if (typeof(T) == typeof(object)) message = "値に変換できません。";
            else message = $"演算対象:{Value}";

            throw new ErrorAssembleException(Error.ErrorCodeEnum.E0004, message);
        }

        /// <summary>
        /// 符号に変更します。
        /// </summary>
        /// <exception cref="InvalidAIValueException"></exception>
        public void ChangeToSign()
        {
            if (!this.IsOperationSign())
            {
                throw new InvalidAIValueException("+と-以外は変換できません。");
            }

            this.ValueOperation = this.ValueOperation switch
            {
                OperationTypeEnum.Addition => OperationTypeEnum.PositiveSign,
                OperationTypeEnum.Subtraction => OperationTypeEnum.NegativeSign,
                _ => throw new InvalidAIValueException("+と-以外は変換できません。")
            };
        }

        /// <summary>
        /// イコールの判断
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public bool Equals(AIValue value)
        {
            if (ValueType != ValueTypeEnum.None && ValueType != ValueTypeEnum.Function &&
                value.ValueType != ValueTypeEnum.None && value.ValueType != ValueTypeEnum.Function)
            {
                if ((ValueType & ValueTypeEnum.String) != 0 && (value.ValueType & ValueTypeEnum.String) != 0)
                    return ValueString == value.ValueString;
                if ((ValueType & ValueTypeEnum.Int32) != 0 && (value.ValueType & ValueTypeEnum.Int32) != 0)
                    return ValueInt32 == value.ValueInt32;
                if ((ValueType & ValueTypeEnum.Bool) != 0 && (value.ValueType & ValueTypeEnum.Bool) != 0)
                    return ValueBool == value.ValueBool;
                if ((ValueType & ValueTypeEnum.Bytes) != 0 && (value.ValueType & ValueTypeEnum.Bytes) != 0)
                    return ValueBytes.AsSpan().SequenceEqual(value.ValueBytes);
            }
            var aiValue = AIValue.Equal(this, value, default(AsmLoad), default(AsmAddress?), null);
            return aiValue.ValueBool;
        }

        /// <summary>
        /// オペレーションかを判断する
        /// </summary>
        /// <returns></returns>
        public bool IsOperation()
        {
            return ValueType.HasFlag(ValueTypeEnum.Operation);
        }

        /// <summary>
        /// オペレーションを判断する
        /// </summary>
        /// <param name="operationType"></param>
        /// <returns></returns>
        public bool IsOperation(OperationTypeEnum operationType)
        {
            return ValueType.HasFlag(ValueTypeEnum.Operation) && ValueOperation == operationType;
        }

        /// <summary>
        /// 数値の前に付けられる記号　+, -, %
        /// </summary>
        /// <returns></returns>
        public bool IsOperationSignOrBNumber()
        {
            return ValueType.HasFlag(ValueTypeEnum.Operation) &&
                   (ValueOperation == OperationTypeEnum.Addition || 
                    ValueOperation == OperationTypeEnum.Subtraction || 
                    ValueOperation == OperationTypeEnum.Remainder);
        }

        /// <summary>
        /// 符号を調査する
        /// </summary>
        /// <returns></returns>
        public bool IsOperationSign()
        {
            return ValueType.HasFlag(ValueTypeEnum.Operation) &&
                   (ValueOperation == OperationTypeEnum.Addition ||
                    ValueOperation == OperationTypeEnum.Subtraction);
        }

        /// <summary>
        /// 値を確定する
        /// </summary>
        /// <param name="asmLoad"></param>
        /// <param name="asmAddress"></param>
        public void SetValue(AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            SetValue(asmLoad, asmAddress, null);
        }

        /// <summary>
        /// 値を確定する
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        public void SetValue(AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            // 値が決まっているものは処理しない。
            switch (ValueType)
            {
                case ValueTypeEnum.None:
                    SetValueForNone(asmLoad, asmAddress, entryLabels);
                    break;
                case ValueTypeEnum.Function:
                    SetValueForFunction(asmLoad, asmAddress);
                    break;
            }
        }

        /// <summary>
        /// 値が確定できるか確認をする
        /// </summary>
        /// <param name="asmLoad"></param>
        /// <param name="asmAddress"></param>
        /// <returns></returns>
        public bool TrySetValue(AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            switch (ValueType)
            {
                case ValueTypeEnum.None:
                    return TrySetValueForNone(asmLoad, asmAddress, entryLabels);
                case ValueTypeEnum.Function:
                    try
                    {
                        SetValueForFunction(asmLoad, asmAddress);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                default:
                    return true;
            }
        }

        private void CopyFrom(AIValue value)
        {
            ValueType = value.ValueType;
            ValueInt32 = value.ValueInt32;
            ValueInt32Type = value.ValueInt32Type;
            ValueBool = value.ValueBool;
            ValueString = value.ValueString;
            ValueBytes = value.ValueBytes;
            ValueOperation = value.ValueOperation;
        }

        private bool TrySetValueForNone(AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            var raw = _value ?? "";
            var span = raw.AsSpan();

            if (TryParseNumberLiteral(span, out var intType, out var intVal, out var isOverflow))
            {
                if (isOverflow)
                {
                    return false;
                }
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = intType;
                ValueInt32 = intVal;
                return true;
            }

            if (raw.Length > 0 && (raw[0] == '\"' || raw[0] == '\'' || raw[0] == '@'))
            {
                try
                {
                    if (AIString.TryParseCharMap(raw, asmLoad, out var charMap, out var resultString, out var validEscapeSequence))
                    {
                        if (!validEscapeSequence)
                        {
                            return false;
                        }
                        ApplyCharMapValue(raw, asmLoad, charMap, resultString);
                        return true;
                    }
                }
                catch
                {
                    return false;
                }
            }

            if (raw == "$")
            {
                if (!asmAddress.HasValue)
                {
                    return false;
                }
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = ValueInt32TypeEnum.Hex;
                ValueInt32 = (int)asmAddress.Value.Program;
                return true;
            }

            if (raw == "$$")
            {
                if (!asmAddress.HasValue || (asmLoad != default && !asmAddress.Value.Output.HasValue))
                {
                    return false;
                }
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = ValueInt32TypeEnum.Hex;
                ValueInt32 = (int)asmAddress.Value.Output;
                return true;
            }

            if (raw.Length == 5 && raw[0] == '#' && string.Equals(raw, "#TRUE", StringComparison.OrdinalIgnoreCase))
            {
                ValueType = ValueTypeEnum.Bool;
                ValueBool = true;
                return true;
            }

            if (raw.Length == 6 && raw[0] == '#' && string.Equals(raw, "#FALSE", StringComparison.OrdinalIgnoreCase))
            {
                ValueType = ValueTypeEnum.Bool;
                ValueBool = false;
                return true;
            }

            if (asmLoad == default)
            {
                return false;
            }

            Label label;
            if (asmLoad.TryFindSingleLabelFast(raw, out var fastLabel))
            {
                if (fastLabel == default)
                {
                    return false;
                }
                label = fastLabel;
            }
            else
            {
                var labels = asmLoad.FindLabels(raw);
                if (labels.Length != 1)
                {
                    return false;
                }
                label = labels[0];
            }
            if (entryLabels != null && entryLabels.Any(m => m == label))
            {
                return false;
            }

            if (label.DataType != Label.DataTypeEnum.Value)
            {
                entryLabels ??= new List<Label>(4);
                entryLabels.Add(label);
                try
                {
                    if (!label.TryCalculation(entryLabels))
                    {
                        return false;
                    }
                }
                finally
                {
                    entryLabels.RemoveAt(entryLabels.Count - 1);
                }
            }

            CopyFrom(label.Value);
            return true;
        }

        private void ApplyCharMapValue(string raw, AsmLoad asmLoad, string charMap, string resultString)
        {
            ValueCharMap = charMap;
            ValueString = resultString;
            ValueType |= ValueTypeEnum.Bytes;
            if (AIString.IsChar(raw, asmLoad))
            {
                ValueType |= ValueTypeEnum.Char;
                ValueBytes = AIString.GetBytesByChar(raw, asmLoad);
            }
            else
            {
                ValueType |= ValueTypeEnum.String;
                ValueBytes = AIString.GetBytesByString(raw, asmLoad);
            }

            if (ValueBytes.Length > 0 && ValueBytes.Length <= 2)
            {
                ValueType |= ValueTypeEnum.Int32;
                ValueInt32Type = ValueInt32TypeEnum.Hex;
                if (ValueBytes.Length == 2)
                {
                    ValueInt32 = ValueBytes[0] * 256 + ValueBytes[1];
                }
                else
                {
                    ValueInt32 = ValueBytes[0];
                }
            }
        }

        private void SetValueForNone(AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            var raw = _value ?? "";
            if (TryParseNumberLiteral(raw.AsSpan(), out var intType, out var intVal, out var isOverflow))
            {
                if (isOverflow)
                {
                    throw new InvalidAIValueException($"数値に変換できませんでした。[{raw}]");
                }
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = intType;
                ValueInt32 = intVal;
            }
            else if (raw.Length > 0 && (raw[0] == '\"' || raw[0] == '\'' || raw[0] == '@') &&
                     AIString.TryParseCharMap(raw, asmLoad, out var charMap, out var resultString, out var validEscapeSequence))
            {
                if (!validEscapeSequence)
                {
                    throw new InvalidAIStringEscapeSequenceException($"有効なエスケープシーケンスではありません。[{raw}]", raw);
                }

                ApplyCharMapValue(raw, asmLoad, charMap, resultString);
            }
            else if (raw == "$")
            {
                if (!asmAddress.HasValue)
                {
                    throw new ArgumentNullException(nameof(asmAddress));
                }
                // プログラム・ロケーションカウンター
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = ValueInt32TypeEnum.Hex;
                ValueInt32 = (int)asmAddress.Value.Program;
            }
            else if (raw == "$$")
            {
                if (!asmAddress.HasValue)
                {
                    throw new ArgumentNullException(nameof(asmAddress));
                }

                if (asmLoad != default && !asmAddress.Value.Output.HasValue)
                {
                    // アウトプットアドレスが確定していない
                    throw new OutputAddressUsageException();
                }

                // アウトプット・ロケーションカウンター
                ValueType = ValueTypeEnum.Int32;
                ValueInt32Type = ValueInt32TypeEnum.Hex;
                ValueInt32 = (int)asmAddress.Value.Output;
            }
            else if (raw.Length == 5 && raw[0] == '#' && string.Equals(raw, "#TRUE", StringComparison.OrdinalIgnoreCase))
            {
                ValueType = ValueTypeEnum.Bool;
                ValueBool = true;
            }
            else if (raw.Length == 6 && raw[0] == '#' && string.Equals(raw, "#FALSE", StringComparison.OrdinalIgnoreCase))
            {
                ValueType = ValueTypeEnum.Bool;
                ValueBool = false;
            }
            else
            {
                if (asmLoad == default)
                {
                    throw new ArgumentNullException(nameof(asmLoad));
                }

                Label label;
                if (asmLoad.TryFindSingleLabelFast(raw, out var fastLabel))
                {
                    label = fastLabel;
                }
                else
                {
                    var labels = asmLoad.FindLabels(raw);
                    if (labels.Length > 1)
                    {
                        if (labels.Any(m => m.LabelLevel == Label.LabelLevelEnum.AnonLabel))
                        {
                            throw new InvalidAIValueLabelAmbiguousException(InvalidAIValueLabelAmbiguousException.LabelType.Anonymous, "");
                        }
                        else
                        {
                            throw new InvalidAIValueLabelAmbiguousException(InvalidAIValueLabelAmbiguousException.LabelType.Normal, string.Join(", ", labels.Select(m => m.LabelShortName)));
                        }
                    }
                    label = labels.Length == 1 ? labels[0] : default;
                }

                if (label == default)
                {
                    throw new InvalidAIValueException($"未定義:{raw}");
                }

                // 再エントリーチェック
                if (entryLabels != null && entryLabels.Any(m => m == label))
                {
                    throw new CircularReferenceException($"ラベル:{raw}");
                }

                if (label.DataType != Label.DataTypeEnum.Value)
                {
                    if (label.LabelType == Label.LabelTypeEnum.Adr &&
                        label.ValueString == "$" &&
                        !label.GetLabelAddress().HasValue)
                    {
                        if (asmLoad.Share.AsmSuperAssembleMode.IsE0011 &&
                            asmLoad.Share.AsmSuperAssembleMode.E0011_AddressDictionary.TryGetValue(label.LabelFullName, out var predictedAddress))
                        {
                            label.PredictCalculation(predictedAddress);
                        }
                        else
                        {
                            throw new UnresolvedProgramAddressException(label);
                        }
                    }
                    else
                    {
                        entryLabels ??= new List<Label>(4);
                        entryLabels.Add(label);
                        try
                        {
                            label.Calculation(entryLabels);
                        }
                        catch (ErrorAssembleException)
                        {
                            if (label.LabelType == Label.LabelTypeEnum.Adr &&
                                label.ValueString == "$")
                            {
                                if (asmLoad.Share.AsmSuperAssembleMode.IsE0011 &&
                                    asmLoad.Share.AsmSuperAssembleMode.E0011_AddressDictionary.TryGetValue(label.LabelFullName, out var predictedAddress))
                                {
                                    label.PredictCalculation(predictedAddress);
                                }
                                else
                                {
                                    throw new UnresolvedProgramAddressException(label);
                                }
                            }
                            else
                            {
                                throw;
                            }
                        }
                        finally
                        {
                            entryLabels.RemoveAt(entryLabels.Count - 1);
                        }
                    }
                }

                CopyFrom(label.Value);
            }
        }

        /// <summary>
        /// ファンクションの値を求める
        /// </summary>
        /// <param name="asmLoad"></param>
        /// <param name="asmAddress"></param>
        /// <exception cref="InvalidAIValueException"></exception>
        private void SetValueForFunction(AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            var startIndex = Value.IndexOf('(');
            var functionName = Value.Substring(0, startIndex).Trim();
            var function = asmLoad.FindFunction(functionName);

            var lastIndex = Value.LastIndexOf(')');
            if (function == default || lastIndex == -1)
            {
                throw new InvalidAIValueException($"Functionが見つかりませんでした。{functionName}");
            }
            var arguments = AIName.ParseArguments(Value.Substring(startIndex + 1, lastIndex - startIndex - 1));

            var calcValue = function.Calculation(arguments, asmLoad, asmAddress);

            ValueType = calcValue.ValueType;
            ValueInt32 = calcValue.ValueInt32;
            ValueInt32Type = calcValue.ValueInt32Type;
            ValueBool = calcValue.ValueBool;
            ValueString = calcValue.ValueString;
            ValueOperation = calcValue.ValueOperation;
        }

        /// <summary>
        /// 数値項目の判断
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public static bool IsNumber(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            return TryParseNumberLiteral(value.AsSpan(), out _, out _, out _);
        }


        /// <summary>
        /// 値を計算する
        /// </summary>
        /// <param name="operation"></param>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static AIValue Calculation(AIValue operation, AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            return Calculation(operation, firstValue, asmLoad, asmAddress, null);
        }

        /// <summary>
        /// 値を計算する
        /// </summary>
        /// <param name="operation"></param>
        /// <param name="firstValue"></param>
        /// <param name="asmLoad"></param>
        /// <param name="asmAddress"></param>
        /// <param name="entryLabels"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static AIValue Calculation(AIValue operation, AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            if (operation.ValueType != ValueTypeEnum.Operation)
            {
                throw new InvalidOperationException("演算子が必要な場所に、それ以外の値が指定されました。");
            }

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Negation:
                    return AIValue.Negation(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.BitwiseComplement:
                    return AIValue.BitwiseComplement(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.PositiveSign:
                    return AIValue.PositiveSign(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.NegativeSign:
                    return AIValue.NegativeSign(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Low:
                    return AIValue.Low(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.High:
                    return AIValue.High(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Exists:
                    return AIValue.Exists(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Text:
                    return AIValue.Text(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Forward:
                    return AIValue.Forward(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Backward:
                    return AIValue.Backward(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Near:
                    return AIValue.Near(firstValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Far:
                    return AIValue.Far(firstValue, asmLoad, asmAddress, entryLabels);
                default:
                    throw new InvalidOperationException();
            }
        }

        public static AIValue Calculation(AIValue operation, AIValue firstValue, AIValue secondPopValue, AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            return Calculation(operation, firstValue, secondPopValue, asmLoad, asmAddress, null);
        }

        /// <summary>
        /// 値を計算する
        /// </summary>
        /// <param name="operation"></param>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static AIValue Calculation(AIValue operation, AIValue firstValue, AIValue secondPopValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            if (operation.ValueType != ValueTypeEnum.Operation)
            {
                throw new InvalidOperationException("演算子が必要な場所に、それ以外の値が指定されました。");
            }

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Addition:
                    return AIValue.Plus(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Subtraction:
                    return AIValue.Minus(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Multiplication:
                    return AIValue.Multiplication(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Division:
                    return AIValue.Division(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Remainder:
                    return AIValue.Remainder(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.LeftShift:
                    return AIValue.LeftShift(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.RightShift:
                    return AIValue.RightShift(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Less:
                    return AIValue.Less(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Greater:
                    return AIValue.Greater(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.LessEqual:
                    return AIValue.LessEqual(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.GreaterEqual:
                    return AIValue.GreaterEqual(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Equal:
                    return AIValue.Equal(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.NotEqual:
                    return AIValue.NotEqual(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.And:
                    return AIValue.And(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Xor:
                    return AIValue.Xor(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.Or:
                    return AIValue.Or(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.ConditionalAnd:
                    return AIValue.ConditionalAnd(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                case OperationTypeEnum.ConditionalOr:
                    return AIValue.ConditionalOr(firstValue, secondPopValue, asmLoad, asmAddress, entryLabels);
                default:
                    throw new InvalidOperationException();
            }
        }

        public static AIValue Calculation(AIValue operation, AIValue firstValue, AIValue secondPopValue, AIValue thirdPopValue, AsmLoad asmLoad, AsmAddress? asmAddress)
        {
            return Calculation(operation, firstValue, secondPopValue, thirdPopValue, asmLoad, asmAddress, null);
        }

        /// <summary>
        /// 値を計算する
        /// </summary>
        /// <param name="operation"></param>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <param name="thirdPopValue"></param>
        /// <returns></returns>
        public static AIValue Calculation(AIValue operation, AIValue firstValue, AIValue secondPopValue, AIValue thirdPopValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            if (operation.ValueType != ValueTypeEnum.Operation)
            {
                throw new InvalidOperationException("演算子が必要な場所に、それ以外の値が指定されました。");
            }

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Ternary_Question:
                    firstValue.SetValue(asmLoad, asmAddress, entryLabels);
                    secondPopValue.SetValue(asmLoad, asmAddress, entryLabels);
                    thirdPopValue.SetValue(asmLoad, asmAddress, entryLabels);
                    
                    if (!firstValue.ValueType.HasFlag(ValueTypeEnum.Bool))
                    {
                        throw new InvalidAIValueException($"Bool型の指定が必要です。[{firstValue.Value}]");
                    }

                    if ((secondPopValue.ValueType & thirdPopValue.ValueType) == ValueTypeEnum.None)
                    {
                        throw new InvalidAIValueException($"同一の型の指定が必要です。[{secondPopValue.Value},{thirdPopValue.Value}]");
                    }

                    if (firstValue.ValueBool)
                    {
                        return secondPopValue;
                    }
                    else
                    {
                        return thirdPopValue;
                    }
                default:
                    throw new InvalidOperationException();
            }
        }

        /// <summary>
        /// !:反転
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Negation(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(~firstValue.ValueInt32, firstValue.ValueInt32Type);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bool))
            {
                return new AIValue(!firstValue.ValueBool);
            }
            else
            {
                throw new InvalidAIValueException($"指定できる型は、数値型もしくはBool型です。{firstValue.Value}");
            }
        }

        /// <summary>
        /// ~:ビット反転
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue BitwiseComplement(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(~firstValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、数値型です。{firstValue.Value}");
        }

        /// <summary>
        /// +:プラス符号
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue PositiveSign(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、数値型です。{firstValue.Value}");
        }

        /// <summary>
        /// -:マイナス符号
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue NegativeSign(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(0 - firstValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、数値型です。{firstValue.Value}");
        }

        /// <summary>
        /// low:下位バイト
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Low(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 & 0xFF, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、数値型です。{firstValue.Value}");
        }

        /// <summary>
        /// high:上位バイト
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue High(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue((firstValue.ValueInt32 & 0xFF00) / 256, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、数値型です。{firstValue.Value}");
        }

        /// <summary>
        /// exists:ラベルの存在チェック
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Exists(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            if (firstValue.TrySetValue(asmLoad, asmAddress, entryLabels))
            {
                return new AIValue(true);
            }
            else
            {
                return new AIValue(false);
            }
        }

        /// <summary>
        /// text:ラベルの設定値を取得
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Text(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            var label = asmLoad.FindLabel(firstValue.OriginalValue);
            if (label == default)
            {
                throw new InvalidAIValueException($"未定義:{firstValue.OriginalValue}");
            }
            return new AIValue(label.ValueString, ValueTypeEnum.String);

        }

        /// <summary>
        /// forward:前方ラベルを取得します
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Forward(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            return InternalLabel(MacroValueEnum.Forward, firstValue, asmLoad, asmAddress, entryLabels);
        }

        /// <summary>
        /// backward:前方ラベルを取得します
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Backward(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            return InternalLabel(MacroValueEnum.Backward, firstValue, asmLoad, asmAddress, entryLabels);
        }

        /// <summary>
        /// Far:遠いラベルを取得します
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Far(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            return InternalLabel(MacroValueEnum.Far, firstValue, asmLoad, asmAddress, entryLabels);
        }

        /// <summary>
        /// near:近くのラベルを取得します
        /// </summary>
        /// <param name="firstValue"></param>
        /// <returns></returns>
        private static AIValue Near(AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            return InternalLabel(MacroValueEnum.Near, firstValue, asmLoad, asmAddress, entryLabels);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="valueEnum"></param>
        /// <param name="firstValue"></param>
        /// <param name="asmLoad"></param>
        /// <param name="asmAddress"></param>
        /// <param name="entryLabels"></param>
        /// <returns></returns>
        private static AIValue InternalLabel(MacroValueEnum valueEnum, AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            var labels = asmLoad.FindLabels(firstValue.OriginalValue);
            switch (valueEnum)
            {
                case MacroValueEnum.Forward:
                case MacroValueEnum.Backward:
                case MacroValueEnum.Near:
                case MacroValueEnum.Far:
                    if (labels.Length == 0)
                    {
                        throw new InvalidAIValueException($"未定義:{firstValue.OriginalValue}");
                    }
                    break;
                default:
                    throw new InvalidOperationException();
            }
            var startOututAddress = asmLoad.Share.AsmORGs.Where(m => m.OutputAddress <= asmAddress.Value.Output).OrderByDescending(m => m.OutputAddress).FirstOrDefault()?.OutputAddress ?? 0;
            var endOututAddress = asmLoad.Share.AsmORGs.Where(m => m.OutputAddress > asmAddress.Value.Output).OrderByDescending(m => m.OutputAddress).FirstOrDefault()?.OutputAddress ?? uint.MaxValue;

            var values = labels.Where(m => m.LineItem.LineDetailItem.Address.Value.Output >= startOututAddress &&
                                           m.LineItem.LineDetailItem.Address.Value.Output <  endOututAddress)
                               .Select(m => new AIValue(m.LabelFullName, ValueTypeEnum.None)).ToArray();
            foreach (var item in values)
            {
                item.SetValue(asmLoad, asmAddress);
            }

            var orderedAIValues = default(IOrderedEnumerable<AIValue>);
            switch (valueEnum)
            {
                case MacroValueEnum.Forward:
                    orderedAIValues = values.Where(m => m.ValueInt32 >= asmAddress.Value.Program).OrderBy(m => m.ValueInt32);
                    break;
                case MacroValueEnum.Backward:
                    orderedAIValues = values.Where(m => m.ValueInt32 <= asmAddress.Value.Program).OrderByDescending(m => m.ValueInt32);
                    break;
                case MacroValueEnum.Near:
                    orderedAIValues = values.OrderBy(m => Math.Abs(m.ValueInt32 - asmAddress.Value.Program)).ThenByDescending(m => m.ValueInt32);
                    break;
                case MacroValueEnum.Far:
                    orderedAIValues = values.OrderByDescending(m => Math.Abs(m.ValueInt32 - asmAddress.Value.Program)).ThenByDescending(m => m.ValueInt32);
                    break;
                default:
                    throw new InvalidOperationException();
            }

            if (orderedAIValues.Count() == 0)
            {
                throw new InvalidAIValueLabelOperatorException(valueEnum.ToString());
            }
            return orderedAIValues.First();
        }

        /// <summary>
        /// +:プラス
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Plus(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.String) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.String))
            {
                return new AIValue(firstValue.ValueString + secondValue.ValueString, ValueTypeEnum.String);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                     secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 + secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型もしくは文字列型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// -:マイナス
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Minus(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 - secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// *:掛け算
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Multiplication(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 * secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// /:割り算
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Division(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 / secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// %:余り
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Remainder(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 % secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }


        /// <summary>
        /// <<:左シフト
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <returns></returns>
        private static AIValue LeftShift(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 << secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// >>:右シフト
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue RightShift(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 >> secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// <:より小さい
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Less(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 < secondValue.ValueInt32);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// >:より大きい
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <returns></returns>
        private static AIValue Greater(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 > secondValue.ValueInt32);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// <=:以下
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <returns></returns>
        private static AIValue LessEqual(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 <= secondValue.ValueInt32);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// >=:以上
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondPopValue"></param>
        /// <returns></returns>
        private static AIValue GreaterEqual(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 >= secondValue.ValueInt32);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// ==:イコール
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Equal(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.String) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.String))
            {
                return new AIValue(firstValue.ValueString == secondValue.ValueString);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                     secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 == secondValue.ValueInt32);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bool) &&
                     secondValue.ValueType.HasFlag(ValueTypeEnum.Bool))
            {
                return new AIValue(firstValue.ValueBool == secondValue.ValueBool);
            }
            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bytes) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Bytes))
            {
                return new AIValue(firstValue.ValueBytes.SequenceEqual(secondValue.ValueBytes));
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型、Bool型もしくは文字列型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// !=:Notイコール
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue NotEqual(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.String) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.String))
            {
                return new AIValue(firstValue.ValueString != secondValue.ValueString);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                     secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 != secondValue.ValueInt32);
            }
            else if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bool) &&
                     secondValue.ValueType.HasFlag(ValueTypeEnum.Bool))
            {
                return new AIValue(firstValue.ValueBool != secondValue.ValueBool);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型、Bool型もしくは文字列型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// &:And
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue And(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 & secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// ^:Xor
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Xor(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 ^ secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// |:Or
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue Or(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Int32) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Int32))
            {
                return new AIValue(firstValue.ValueInt32 | secondValue.ValueInt32, firstValue.ValueInt32Type);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型で数値型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// ||:Or
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue ConditionalOr(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bool) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Bool))
            {
                return new AIValue(firstValue.ValueBool || secondValue.ValueBool);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型でBool型です。{firstValue.Value},{secondValue.Value}");
        }

        /// <summary>
        /// &&:And
        /// </summary>
        /// <param name="firstValue"></param>
        /// <param name="secondValue"></param>
        /// <returns></returns>
        private static AIValue ConditionalAnd(AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels)
        {
            firstValue.SetValue(asmLoad, asmAddress, entryLabels);
            secondValue.SetValue(asmLoad, asmAddress, entryLabels);

            if (firstValue.ValueType.HasFlag(ValueTypeEnum.Bool) &&
                secondValue.ValueType.HasFlag(ValueTypeEnum.Bool))
            {
                return new AIValue(firstValue.ValueBool && secondValue.ValueBool);
            }

            throw new InvalidAIValueException($"指定できる型は、同じ型でBool型です。{firstValue.Value},{secondValue.Value}");
        }

        internal static bool TryCalculation(AIValue operation, AIValue firstValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels, out AIValue result)
        {
            result = default;
            if (operation.ValueType != ValueTypeEnum.Operation)
            {
                return false;
            }

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Exists:
                    result = new AIValue(firstValue.TrySetValue(asmLoad, asmAddress, entryLabels));
                    return true;
                case OperationTypeEnum.Text:
                    if (asmLoad == default) return false;
                    try
                    {
                        var label = asmLoad.FindLabel(firstValue.OriginalValue);
                        if (label == default) return false;
                        result = new AIValue(label.ValueString, ValueTypeEnum.String);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                case OperationTypeEnum.Forward:
                case OperationTypeEnum.Backward:
                case OperationTypeEnum.Near:
                case OperationTypeEnum.Far:
                    try
                    {
                        result = Calculation(operation, firstValue, asmLoad, asmAddress, entryLabels);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
            }

            if (!firstValue.TrySetValue(asmLoad, asmAddress, entryLabels))
            {
                return false;
            }

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Negation:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue(~firstValue.ValueInt32, firstValue.ValueInt32Type);
                        return true;
                    }
                    if ((firstValue.ValueType & ValueTypeEnum.Bool) != 0)
                    {
                        result = new AIValue(!firstValue.ValueBool);
                        return true;
                    }
                    return false;
                case OperationTypeEnum.BitwiseComplement:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue(~firstValue.ValueInt32, firstValue.ValueInt32Type);
                        return true;
                    }
                    return false;
                case OperationTypeEnum.PositiveSign:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue(firstValue.ValueInt32, firstValue.ValueInt32Type);
                        return true;
                    }
                    return false;
                case OperationTypeEnum.NegativeSign:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue(0 - firstValue.ValueInt32, firstValue.ValueInt32Type);
                        return true;
                    }
                    return false;
                case OperationTypeEnum.Low:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue(firstValue.ValueInt32 & 0xFF, firstValue.ValueInt32Type);
                        return true;
                    }
                    return false;
                case OperationTypeEnum.High:
                    if ((firstValue.ValueType & ValueTypeEnum.Int32) != 0)
                    {
                        result = new AIValue((firstValue.ValueInt32 & 0xFF00) / 256, firstValue.ValueInt32Type);
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        internal static bool TryCalculation(AIValue operation, AIValue firstValue, AIValue secondValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels, out AIValue result)
        {
            result = default;
            if (operation.ValueType != ValueTypeEnum.Operation)
            {
                return false;
            }

            if (!firstValue.TrySetValue(asmLoad, asmAddress, entryLabels) ||
                !secondValue.TrySetValue(asmLoad, asmAddress, entryLabels))
            {
                return false;
            }

            bool bothInt = (firstValue.ValueType & ValueTypeEnum.Int32) != 0 && (secondValue.ValueType & ValueTypeEnum.Int32) != 0;
            bool bothStr = (firstValue.ValueType & ValueTypeEnum.String) != 0 && (secondValue.ValueType & ValueTypeEnum.String) != 0;
            bool bothBool = (firstValue.ValueType & ValueTypeEnum.Bool) != 0 && (secondValue.ValueType & ValueTypeEnum.Bool) != 0;

            switch (operation.ValueOperation)
            {
                case OperationTypeEnum.Addition:
                    if (bothStr) { result = new AIValue(firstValue.ValueString + secondValue.ValueString, ValueTypeEnum.String); return true; }
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 + secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Subtraction:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 - secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Multiplication:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 * secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Division:
                    if (bothInt && secondValue.ValueInt32 != 0) { result = new AIValue(firstValue.ValueInt32 / secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Remainder:
                    if (bothInt && secondValue.ValueInt32 != 0) { result = new AIValue(firstValue.ValueInt32 % secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.LeftShift:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 << secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.RightShift:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 >> secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Less:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 < secondValue.ValueInt32); return true; }
                    return false;
                case OperationTypeEnum.Greater:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 > secondValue.ValueInt32); return true; }
                    return false;
                case OperationTypeEnum.LessEqual:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 <= secondValue.ValueInt32); return true; }
                    return false;
                case OperationTypeEnum.GreaterEqual:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 >= secondValue.ValueInt32); return true; }
                    return false;
                case OperationTypeEnum.Equal:
                    if (bothStr) { result = new AIValue(firstValue.ValueString == secondValue.ValueString); return true; }
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 == secondValue.ValueInt32); return true; }
                    if (bothBool) { result = new AIValue(firstValue.ValueBool == secondValue.ValueBool); return true; }
                    if ((firstValue.ValueType & ValueTypeEnum.Bytes) != 0 && (secondValue.ValueType & ValueTypeEnum.Bytes) != 0)
                    {
                        result = new AIValue(firstValue.ValueBytes.AsSpan().SequenceEqual(secondValue.ValueBytes));
                        return true;
                    }
                    return false;
                case OperationTypeEnum.NotEqual:
                    if (bothStr) { result = new AIValue(firstValue.ValueString != secondValue.ValueString); return true; }
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 != secondValue.ValueInt32); return true; }
                    if (bothBool) { result = new AIValue(firstValue.ValueBool != secondValue.ValueBool); return true; }
                    return false;
                case OperationTypeEnum.And:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 & secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Xor:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 ^ secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.Or:
                    if (bothInt) { result = new AIValue(firstValue.ValueInt32 | secondValue.ValueInt32, firstValue.ValueInt32Type); return true; }
                    return false;
                case OperationTypeEnum.ConditionalAnd:
                    if (bothBool) { result = new AIValue(firstValue.ValueBool && secondValue.ValueBool); return true; }
                    return false;
                case OperationTypeEnum.ConditionalOr:
                    if (bothBool) { result = new AIValue(firstValue.ValueBool || secondValue.ValueBool); return true; }
                    return false;
                default:
                    return false;
            }
        }

        internal static bool TryCalculation(AIValue operation, AIValue firstValue, AIValue secondPopValue, AIValue thirdPopValue, AsmLoad asmLoad, AsmAddress? asmAddress, List<Label> entryLabels, out AIValue result)
        {
            result = default;
            if (operation.ValueType != ValueTypeEnum.Operation || operation.ValueOperation != OperationTypeEnum.Ternary_Question)
            {
                return false;
            }

            if (!firstValue.TrySetValue(asmLoad, asmAddress, entryLabels) ||
                !secondPopValue.TrySetValue(asmLoad, asmAddress, entryLabels) ||
                !thirdPopValue.TrySetValue(asmLoad, asmAddress, entryLabels))
            {
                return false;
            }

            if ((firstValue.ValueType & ValueTypeEnum.Bool) == 0 ||
                (secondPopValue.ValueType & thirdPopValue.ValueType) == ValueTypeEnum.None)
            {
                return false;
            }

            result = firstValue.ValueBool ? secondPopValue : thirdPopValue;
            return true;
        }

        internal static bool TryParseNumberLiteral(ReadOnlySpan<char> span, out ValueInt32TypeEnum intType, out int intVal, out bool isOverflow)
        {
            if (span.IsEmpty)
            {
                intType = ValueInt32TypeEnum.None;
                intVal = 0;
                isOverflow = false;
                return false;
            }

            if (TryParseHexSpan(span, out intVal, out isOverflow))
            {
                intType = ValueInt32TypeEnum.Hex;
                return true;
            }
            if (TryParseBinSpan(span, out intVal, out isOverflow))
            {
                intType = ValueInt32TypeEnum.Bin;
                return true;
            }
            if (TryParseOctSpan(span, out intVal, out isOverflow))
            {
                intType = ValueInt32TypeEnum.Oct;
                return true;
            }
            if (TryParseDecSpan(span, out intVal, out isOverflow))
            {
                intType = ValueInt32TypeEnum.Dec;
                return true;
            }

            intType = ValueInt32TypeEnum.None;
            intVal = 0;
            isOverflow = false;
            return false;
        }

        private static bool TryParseHexSpan(ReadOnlySpan<char> s, out int value, out bool isOverflow)
        {
            value = 0;
            isOverflow = false;
            ReadOnlySpan<char> digits;
            if (s.Length >= 2 && s[0] == '$')
            {
                digits = s.Slice(1);
            }
            else if (s.Length >= 3 && s[0] == '0' && (s[1] == 'x' || s[1] == 'X'))
            {
                digits = s.Slice(2);
            }
            else if (s.Length >= 2 && (s[^1] == 'h' || s[^1] == 'H'))
            {
                digits = s.Slice(0, s.Length - 1);
            }
            else
            {
                return false;
            }

            uint acc = 0;
            int sigDigits = 0;
            for (int i = 0; i < digits.Length; i++)
            {
                char ch = digits[i];
                uint d;
                if (ch >= '0' && ch <= '9') d = (uint)(ch - '0');
                else if (ch >= 'a' && ch <= 'f') d = (uint)(ch - 'a' + 10);
                else if (ch >= 'A' && ch <= 'F') d = (uint)(ch - 'A' + 10);
                else return false;

                if (sigDigits > 0 || d != 0)
                {
                    sigDigits++;
                    if (sigDigits <= 8)
                    {
                        acc = (acc << 4) | d;
                    }
                }
            }

            if (sigDigits > 8)
            {
                isOverflow = true;
                return true;
            }

            value = (int)acc;
            return true;
        }

        private static bool TryParseBinSpan(ReadOnlySpan<char> s, out int value, out bool isOverflow)
        {
            value = 0;
            isOverflow = false;
            ReadOnlySpan<char> digits;
            if (s.Length >= 3 && s[0] == '0' && (s[1] == 'b' || s[1] == 'B'))
            {
                digits = s.Slice(2);
            }
            else if (s.Length >= 2 && (s[^1] == 'b' || s[^1] == 'B'))
            {
                digits = s.Slice(0, s.Length - 1);
            }
            else if (s.Length >= 2 && s[0] == '%')
            {
                digits = s.Slice(1);
            }
            else
            {
                return false;
            }

            uint acc = 0;
            int sigBits = 0;
            bool hasAnyBit = false;
            for (int i = 0; i < digits.Length; i++)
            {
                char ch = digits[i];
                if (ch == '_')
                {
                    continue;
                }
                if (ch == '0')
                {
                    hasAnyBit = true;
                    if (sigBits > 0)
                    {
                        sigBits++;
                        if (sigBits <= 32) acc <<= 1;
                    }
                }
                else if (ch == '1')
                {
                    hasAnyBit = true;
                    sigBits++;
                    if (sigBits <= 32) acc = (acc << 1) | 1u;
                }
                else
                {
                    return false;
                }
            }

            if (!hasAnyBit || sigBits > 32)
            {
                isOverflow = true;
                return true;
            }

            value = (int)acc;
            return true;
        }

        private static bool TryParseOctSpan(ReadOnlySpan<char> s, out int value, out bool isOverflow)
        {
            value = 0;
            isOverflow = false;
            ReadOnlySpan<char> digits;
            if (s.Length >= 3 && s[0] == '0' && (s[1] == 'o' || s[1] == 'O'))
            {
                digits = s.Slice(2);
            }
            else if (s.Length >= 2 && (s[^1] == 'o' || s[^1] == 'O'))
            {
                digits = s.Slice(0, s.Length - 1);
            }
            else
            {
                return false;
            }

            ulong acc = 0;
            bool overflow = false;
            for (int i = 0; i < digits.Length; i++)
            {
                char ch = digits[i];
                if (ch < '0' || ch > '7')
                {
                    return false;
                }
                if (!overflow)
                {
                    acc = (acc << 3) | (uint)(ch - '0');
                    if (acc > uint.MaxValue)
                    {
                        overflow = true;
                    }
                }
            }

            if (overflow)
            {
                isOverflow = true;
                return true;
            }

            value = (int)(uint)acc;
            return true;
        }

        private static bool TryParseDecSpan(ReadOnlySpan<char> s, out int value, out bool isOverflow)
        {
            value = 0;
            isOverflow = false;
            ReadOnlySpan<char> digits = (s[^1] == 'd' || s[^1] == 'D') ? s.Slice(0, s.Length - 1) : s;
            if (digits.IsEmpty)
            {
                return false;
            }

            int idx = 0;
            bool neg = false;
            if (digits[0] == '+' || digits[0] == '-')
            {
                neg = digits[0] == '-';
                idx = 1;
            }
            if (idx >= digits.Length)
            {
                return false;
            }

            long acc = 0;
            bool overflow = false;
            for (int i = idx; i < digits.Length; i++)
            {
                char ch = digits[i];
                if (ch < '0' || ch > '9')
                {
                    return false;
                }
                if (!overflow)
                {
                    acc = acc * 10 + (ch - '0');
                    long check = neg ? -acc : acc;
                    if (check < int.MinValue || check > int.MaxValue)
                    {
                        overflow = true;
                    }
                }
            }

            if (overflow)
            {
                isOverflow = true;
                return true;
            }

            value = (int)(neg ? -acc : acc);
            return true;
        }

    }
}
