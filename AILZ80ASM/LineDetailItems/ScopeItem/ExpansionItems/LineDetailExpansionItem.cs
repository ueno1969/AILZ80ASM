using AILZ80ASM.Assembler;
using System;
using System.Collections.Generic;

namespace AILZ80ASM.LineDetailItems.ScopeItem.ExpansionItems
{
    public class LineDetailExpansionItem
    {
        public LineItem LineItem { get; private set; }
        public AsmAddress Address { get; protected set; }
        public AsmLength Length { get; protected set; }

        public LineDetailExpansionItem(LineItem lineItem)
        {
            LineItem = lineItem;
        }

        internal virtual bool HasBinResult => false;

        internal virtual void AppendBinResults(List<AsmResult> results)
        {
        }

        public virtual AsmResult[] BinResults
        {
            get 
            { 
                return Array.Empty<AsmResult>(); 
            }
        }

        public virtual AsmList List
        {
            get
            {
                return default(AsmList);
            }
        }

        public virtual void PreAssemble(ref AsmAddress asmAddress, AsmLoad asmLoad)
        {
            Address = asmAddress;
        }

        public virtual void AdjustAssemble(ref UInt32 outputAddress)
        {
            Address = new AsmAddress(Address.Program, outputAddress);
        }

        public virtual void Assemble(AsmLoad asmLoad)
        {
        }

    }
}
