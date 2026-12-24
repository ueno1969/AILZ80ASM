﻿using AILZ80ASM.AILight;
using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System.Text.RegularExpressions;

namespace AILZ80ASM.LineDetailItems
{
    public partial class LineDetailItemEqual : LineDetailItem
    {
        private const string RegexPatternEqual = @"^equ\s+(?<value>.+)";
        [GeneratedRegex(RegexPatternEqual, RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex GeneratedRegexPatternEqual();
        private static Regex CompiledRegexPatternEqual => GeneratedRegexPatternEqual();
        public Label EquLabel { get; set; }
        public string LabelValue { get; set; }

        public override AsmList[] Lists
        {
            get
            {
                if (!AsmLoad.Share.IsOutputList)
                {
                    return new AsmList[] { };
                }

                return new[]
                {
                    AsmList.CreateLineItemEqual(EquLabel, this.LineItem)
                };
            }
        }

        private LineDetailItemEqual(LineItem lineItem, string labelValue, AsmLoad asmLoad)
            : base(lineItem, asmLoad)
        {
            LabelValue = labelValue;
        }

        public static LineDetailItemEqual Create(LineItem lineItem, AsmLoad asmLoad)
        {
            if (!lineItem.IsCollectOperationString)
            {
                return default(LineDetailItemEqual);
            }

            var op = lineItem.OperationString;
            if (op.Length <= 3 || (op[0] != 'e' && op[0] != 'E'))
            {
                return default(LineDetailItemEqual);
            }

            var matched = CompiledRegexPatternEqual.Match(lineItem.OperationString);
            if (matched.Success)
            {
                var labelValue = matched.Groups["value"].Value.Trim();

                return new LineDetailItemEqual(lineItem, labelValue, asmLoad);
            }

            return default;
        }

        public override void PreAssemble(ref AsmAddress asmAddress)
        {
            base.PreAssemble(ref asmAddress);

            if (this.EquLabel == default)
            {
                this.AsmLoad.AddError(new ErrorLineItem(this.LineItem, Error.ErrorCodeEnum.E0027));
            }
        }
    }
}
