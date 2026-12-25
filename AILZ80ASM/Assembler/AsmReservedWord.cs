using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AILZ80ASM.Assembler
{
    public class AsmReservedWord
    {
        public string Name { get; set; }
        public bool IsArgumentPath { get; set; }

        private static readonly AsmReservedWord[] ReservedWords = new[]
        {
            new AsmReservedWord { Name = "ORG", IsArgumentPath = false},
            new AsmReservedWord { Name = "ALIGN", IsArgumentPath = false},
            new AsmReservedWord { Name = "DS", IsArgumentPath = false},
            new AsmReservedWord { Name = "DEFS", IsArgumentPath = false},
            new AsmReservedWord { Name = "EQU", IsArgumentPath = false},
            new AsmReservedWord { Name = "CHARMAP", IsArgumentPath = true},
            new AsmReservedWord { Name = "INCLUDE", IsArgumentPath = true},
            new AsmReservedWord { Name = "DB", IsArgumentPath = false},
            new AsmReservedWord { Name = "DEFB", IsArgumentPath = false},
            new AsmReservedWord { Name = "DW", IsArgumentPath = false},
            new AsmReservedWord { Name = "DEFW", IsArgumentPath = false},
            new AsmReservedWord { Name = "DBFIL", IsArgumentPath = false},
            new AsmReservedWord { Name = "DWFIL", IsArgumentPath = false},
            new AsmReservedWord { Name = "ENUM", IsArgumentPath = false},
            new AsmReservedWord { Name = "REPT", IsArgumentPath = false},
            new AsmReservedWord { Name = "REPEAT", IsArgumentPath = false},
            new AsmReservedWord { Name = "MACRO", IsArgumentPath = false},
            new AsmReservedWord { Name = "ENDM", IsArgumentPath = false},
            new AsmReservedWord { Name = "CHECK", IsArgumentPath = false},
            new AsmReservedWord { Name = "ENDC", IsArgumentPath = false},
            new AsmReservedWord { Name = "FUNCTION", IsArgumentPath = false},
            new AsmReservedWord { Name = "END", IsArgumentPath = false},
        };

        private static readonly AsmReservedWord[] ReservedWordsForLabel = ReservedWords.Where(m => m.Name != "MACRO").ToArray();
        private static readonly AsmReservedWord[] ReservedWordsForEndArgument = ReservedWords.Where(m => m.Name == "MACRO" || m.Name == "REPEAT").ToArray();

        internal static readonly HashSet<string> ReservedWordsForLabelSet = new HashSet<string>(ReservedWordsForLabel.Select(m => m.Name), StringComparer.OrdinalIgnoreCase);
        internal static readonly HashSet<string> ReservedWordsForEndArgumentSet = new HashSet<string>(ReservedWordsForEndArgument.Select(m => m.Name), StringComparer.OrdinalIgnoreCase);

        public static AsmReservedWord[] GetReservedWords()
        {
            return ReservedWords;
        }

        public static AsmReservedWord[] GetReservedWordsForLabel()
        {
            return ReservedWordsForLabel;
        }

        public static AsmReservedWord[] GetReservedWordsForEndArgument()
        {
            return ReservedWordsForEndArgument;
        }

        internal static bool IsReservedWordForLabel(ReadOnlySpan<char> token)
        {
            if (token.Length < 2 || token.Length > 8)
            {
                return false;
            }

            foreach (var word in ReservedWordsForLabel)
            {
                if (token.Equals(word.Name.AsSpan(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}