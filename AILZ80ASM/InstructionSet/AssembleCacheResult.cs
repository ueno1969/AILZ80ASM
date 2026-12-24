using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AILZ80ASM.InstructionSet
{
    internal struct AssembleValuePatch
    {
        public int ArgIndex;
        public string ArgKey;
        public InstructionRegister.InstructionRegisterModeEnum Mode;
        public int ByteIndex;
        public int LowByteIndex;
        public int BitShift;
    }

    public class AssembleCacheResult
    {
        public InstructionItem InstructionItem { get; set; }
        public Match PreAssembleMatched { get; set; }
        internal byte[] ResolvedBaseBytes { get; set; }
        internal AssembleValuePatch[] ValuePatches { get; set; }
    }
}
