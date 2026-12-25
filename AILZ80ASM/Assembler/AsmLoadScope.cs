using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AILZ80ASM.Assembler
{
    internal sealed class ScopeSymbolTables
    {
        public List<Label> Labels;
        public List<Macro> Macros;
        public List<Function> Functions;
        public List<string> GlobalLabelNames;
        public string SingleGlobalLabelName;

        public Dictionary<string, Label> LabelsByFullName;
        public Dictionary<string, Dictionary<string, Label>> LabelsByGlobalAndName;
        public HashSet<string> LabelNamesSet;
        public Dictionary<string, string> GlobalLabelNamesDic;
        public Dictionary<string, List<Label>> AnonLabelsByGlobal;
        public Dictionary<string, List<Label>> TmpLabelsByKey;
        public Dictionary<string, Function> FunctionsByFullName;
        public Dictionary<string, Macro> MacrosByFullName;
        public Dictionary<string, List<Macro>> MacrosByShortName;

        public bool HasLabels => Labels != null && Labels.Count > 0;
        public bool HasMacros => Macros != null && Macros.Count > 0;
        public bool HasFunctions => Functions != null && Functions.Count > 0;

        public List<Label> EnsureLabels() => Labels ??= new List<Label>();
        public List<Macro> EnsureMacros() => Macros ??= new List<Macro>();
        public List<Function> EnsureFunctions() => Functions ??= new List<Function>();

        public List<string> EnsureGlobalLabelNames()
        {
            if (GlobalLabelNames == null)
            {
                GlobalLabelNames = new List<string>(4);
                if (SingleGlobalLabelName != null)
                {
                    GlobalLabelNames.Add(SingleGlobalLabelName);
                }
            }
            return GlobalLabelNames;
        }

        public Dictionary<string, string> EnsureGlobalLabelNamesDic()
        {
            if (GlobalLabelNamesDic == null)
            {
                GlobalLabelNamesDic = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (SingleGlobalLabelName != null)
                {
                    GlobalLabelNamesDic.TryAdd(SingleGlobalLabelName, SingleGlobalLabelName);
                }
            }
            return GlobalLabelNamesDic;
        }

        public void RegisterGlobalLabelName(string name)
        {
            if (GlobalLabelNamesDic == null && GlobalLabelNames == null)
            {
                if (SingleGlobalLabelName == null)
                {
                    SingleGlobalLabelName = name;
                    return;
                }
                if (string.Equals(SingleGlobalLabelName, name, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            var dic = EnsureGlobalLabelNamesDic();
            if (dic.TryAdd(name, name))
            {
                EnsureGlobalLabelNames().Add(name);
            }
        }

        public bool ContainsGlobalLabelName(string name)
        {
            if (GlobalLabelNamesDic != null)
            {
                return GlobalLabelNamesDic.ContainsKey(name);
            }
            return SingleGlobalLabelName != null &&
                   string.Equals(SingleGlobalLabelName, name, StringComparison.OrdinalIgnoreCase);
        }

        public bool TryGetGlobalLabelName(string target, out string found)
        {
            if (GlobalLabelNamesDic != null)
            {
                return GlobalLabelNamesDic.TryGetValue(target, out found);
            }
            if (SingleGlobalLabelName != null &&
                string.Equals(SingleGlobalLabelName, target, StringComparison.OrdinalIgnoreCase))
            {
                found = SingleGlobalLabelName;
                return true;
            }
            found = default;
            return false;
        }
    }

    public class AsmLoadScope
    {
        // 実行グローバルラベル
        public string GlobalLabelName { get; set; }

        // 実行ラベル
        public string LabelName { get; set; }

        // 実行ラベル
        public string SubLabelName { get; set; }

        // アセンブル終了フラグ
        public bool AssembleEndFlg { get; set; } = false;

        // シンボルテーブル共有ホルダー
        internal ScopeSymbolTables Tables { get; set; }

        // ラベル
        public List<Label> Labels
        {
            get => Tables.EnsureLabels();
            set { Tables ??= new ScopeSymbolTables(); Tables.Labels = value; }
        }

        // マクロ
        public List<Macro> Macros
        {
            get => Tables.EnsureMacros();
            set { Tables ??= new ScopeSymbolTables(); Tables.Macros = value; }
        }

        // ファンクション
        public List<Function> Functions
        {
            get => Tables.EnsureFunctions();
            set { Tables ??= new ScopeSymbolTables(); Tables.Functions = value; }
        }

        // ネームスペースの保存
        public List<string> GlobalLabelNames
        {
            get => Tables.EnsureGlobalLabelNames();
            set { Tables ??= new ScopeSymbolTables(); Tables.GlobalLabelNames = value; }
        }

        // レジスタラベルアリ
        public bool IsRegisterLabel { get; set; }

        internal bool HasLabels => Tables != null && Tables.HasLabels;
        internal bool HasMacros => Tables != null && Tables.HasMacros;
        internal bool HasFunctions => Tables != null && Tables.HasFunctions;

        internal void InitializeCollections()
        {
            Tables = new ScopeSymbolTables();
        }

        internal void RegisterGlobalLabelName(string globalLabelName)
        {
            Tables.RegisterGlobalLabelName(globalLabelName);
        }

        internal bool ContainsGlobalLabelName(string name)
        {
            return Tables != null && Tables.ContainsGlobalLabelName(name);
        }

        internal bool ContainsLabelName(string name)
        {
            return Tables?.LabelNamesSet != null && Tables.LabelNamesSet.Contains(name);
        }

        internal void RegisterLabelIndex(Label label)
        {
            var t = Tables;
            if (label.LabelName != null)
            {
                (t.LabelNamesSet ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).Add(label.LabelName);
            }
            if (label.LabelFullName != null)
            {
                (t.LabelsByFullName ??= new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase)).TryAdd(label.LabelFullName, label);
            }
            if (label.LabelLevel == Label.LabelLevelEnum.Label &&
                label.GlobalLabelName != null && label.LabelName != null)
            {
                t.LabelsByGlobalAndName ??= new Dictionary<string, Dictionary<string, Label>>(StringComparer.OrdinalIgnoreCase);
                if (!t.LabelsByGlobalAndName.TryGetValue(label.GlobalLabelName, out var simpleDic))
                {
                    simpleDic = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);
                    t.LabelsByGlobalAndName.Add(label.GlobalLabelName, simpleDic);
                }
                simpleDic.TryAdd(label.LabelName, label);
            }
            if (label.LabelLevel == Label.LabelLevelEnum.AnonLabel && label.GlobalLabelName != null)
            {
                t.AnonLabelsByGlobal ??= new Dictionary<string, List<Label>>(StringComparer.Ordinal);
                if (!t.AnonLabelsByGlobal.TryGetValue(label.GlobalLabelName, out var anonList))
                {
                    anonList = new List<Label>();
                    t.AnonLabelsByGlobal.Add(label.GlobalLabelName, anonList);
                }
                anonList.Add(label);
            }
            if (!string.IsNullOrEmpty(label.TmpLabelName))
            {
                t.TmpLabelsByKey ??= new Dictionary<string, List<Label>>(StringComparer.OrdinalIgnoreCase);
                var tmpKey = $"{label.GlobalLabelName}.{label.LabelName}.{label.TmpLabelName}";
                if (!t.TmpLabelsByKey.TryGetValue(tmpKey, out var tmpList))
                {
                    tmpList = new List<Label>();
                    t.TmpLabelsByKey.Add(tmpKey, tmpList);
                }
                tmpList.Add(label);
            }
        }

        public AsmLoadScope CreateScope()
        {
            var asmLoadScope = new AsmLoadScope();

            asmLoadScope.Restore(this);
            asmLoadScope.Tables = this.Tables;

            return asmLoadScope;
        }

        public AsmLoadScope CreateLocalScope()
        {
            var asmLoadScope = new AsmLoadScope();

            asmLoadScope.Restore(this);
            asmLoadScope.Tables = new ScopeSymbolTables();

            return asmLoadScope;
        }

        public void Restore(AsmLoadScope scope)
        {
            this.GlobalLabelName = scope.GlobalLabelName;
            this.LabelName = scope.LabelName;
            this.SubLabelName = scope.SubLabelName;
            this.AssembleEndFlg = scope.AssembleEndFlg;
            this.IsRegisterLabel = scope.IsRegisterLabel;
        }

    }
}
