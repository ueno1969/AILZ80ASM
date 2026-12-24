﻿using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System.Text.RegularExpressions;

namespace AILZ80ASM.LineDetailItems
{
    public partial class LineDetailItemPreProcError : LineDetailItem
    {
        // TODO: ラベルにLASTが使えない仕様になってしまっているので、あとでパーサーを強化して使えるようにする
        private const string RegexPatternError = @"^#ERROR\s+""(?<message>.+)""$";
        [GeneratedRegex(RegexPatternError, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternError();
        private static Regex CompiledRegexPatternError => GeneratedRegexPatternError();
        
        public string Message { get; set; }

        private LineDetailItemPreProcError(LineItem lineItem, AsmLoad asmLoad)
            : base(lineItem, asmLoad)
        {

        }

        public static LineDetailItemPreProcError Create(LineItem lineItem, AsmLoad asmLoad)
        {
            if (!lineItem.IsCollectOperationString)
            {
                return default(LineDetailItemPreProcError);
            }

            var matched = CompiledRegexPatternError.Match(lineItem.OperationString);

            // 開始条件チェック
            if (matched.Success)
            {
                // ラベルが存在していたらエラー
                if (!string.IsNullOrEmpty(lineItem.LabelString))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E1032);
                }

                var lineDetailItemError = new LineDetailItemPreProcError(lineItem, asmLoad)
                {
                    Message = matched.Groups["message"].Value
                };

                return lineDetailItemError;
            }

            return default;
        }

        public override void ExpansionItem()
        {
            throw new ErrorAssembleException(Error.ErrorCodeEnum.E1031, this.Message);
        }
    }
}
