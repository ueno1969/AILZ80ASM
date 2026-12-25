using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AILZ80ASM.InstructionSet;
using AILZ80ASM.Exceptions;
using AILZ80ASM.AILight;
using AILZ80ASM.LineDetailItems;
using AILZ80ASM.LineDetailItems.ScopeItem;
using System.Linq.Expressions;
using System.Reflection.Emit;
using System.Reflection;

namespace AILZ80ASM.Assembler
{
    public partial class AsmLoad
    {
        // アセンブルオプション
        public AsmOption AssembleOption { get; private set; }

        // 命令セット
        public ISA ISA { get; private set; }

        // 共有データ
        public AsmLoadShare Share { get; private set; }

        // スコープデータ
        public AsmLoadScope Scope { get; private set; }

        // スコープの親
        private AsmLoad ParentAsmLoad { get; set; } = default;

        // 状態未変更の通常命令用スコープスナップショットキャッシュ
        private AsmLoad _cachedOperationSnapshot;
        private string _snapGlobalLabelName;
        private string _snapLabelName;
        private string _snapSubLabelName;
        private bool _snapAssembleEndFlg;
        private bool _snapIsRegisterLabel;

        internal AsmLoad GetOperationSnapshot()
        {
            var s = this.Scope;
            if (_cachedOperationSnapshot != null &&
                _snapGlobalLabelName == s.GlobalLabelName &&
                _snapLabelName == s.LabelName &&
                _snapSubLabelName == s.SubLabelName &&
                _snapAssembleEndFlg == s.AssembleEndFlg &&
                _snapIsRegisterLabel == s.IsRegisterLabel)
            {
                return _cachedOperationSnapshot;
            }

            _snapGlobalLabelName = s.GlobalLabelName;
            _snapLabelName = s.LabelName;
            _snapSubLabelName = s.SubLabelName;
            _snapAssembleEndFlg = s.AssembleEndFlg;
            _snapIsRegisterLabel = s.IsRegisterLabel;
            _cachedOperationSnapshot = new AsmLoad(this.AssembleOption, this.ISA, this.Share, s.CreateScope(), this.ParentAsmLoad);
            return _cachedOperationSnapshot;
        }


        public bool IsNamespaceUsed {
            get
            {
                var globalLabelnames = new List<string>();
                var asmLoad = this;

                while (asmLoad != default)
                {
                    globalLabelnames.AddRange(Scope.Labels.GroupBy(m => m.GlobalLabelName).Select(m => m.Key));
                    asmLoad = ParentAsmLoad;
                }

                return globalLabelnames.Count > 1;
            }
        }


        /// <summary>
        /// アセンブルエラー
        /// </summary>
        public ErrorLineItem[] AssembleErrors
        {
            get
            {
                return Share.Errors.Where(m => m.ErrorType == Error.ErrorTypeEnum.Error && (AssembleOption.DisableWarningCodes == default || !AssembleOption.DisableWarningCodes.Any(n => m.ErrorCode == n))).ToArray();
            }
        }

        /// <summary>
        /// アセンブルワーニング
        /// </summary>
        public ErrorLineItem[] AssembleWarnings
        {
            get
            {
                return Share.Errors.Where(m => m.ErrorType == Error.ErrorTypeEnum.Warning && (AssembleOption.DisableWarningCodes == default || !AssembleOption.DisableWarningCodes.Any(n => m.ErrorCode == n))).ToArray();
            }
        }

        /// <summary>
        /// アセンブルインフォメーション
        /// </summary>
        public ErrorLineItem[] AssembleInformation
        {
            get
            {
                return Share.Errors.Where(m => m.ErrorType == Error.ErrorTypeEnum.Information && (AssembleOption.DisableWarningCodes == default || !AssembleOption.DisableWarningCodes.Any(n => m.ErrorCode == n))).ToArray();
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="assembleOption"></param>
        /// <param name="isa"></param>
        public AsmLoad(AsmOption assembleOption, ISA isa)
        {
            AssembleOption = assembleOption;
            ISA = isa;

            Share = new AsmLoadShare();
            Share.Errors = new List<ErrorLineItem>();
            Share.LineDetailItemForExpandItem = default;
            Share.AsmORGs = new List<AsmORG>() { new AsmORG() };
            Share.LoadFiles = new Stack<FileInfo>();
            Share.LoadMacros = new Stack<Macro>();
            Share.ListedFiles = new List<FileInfo>();
            Share.ListedFileNamesSet = new HashSet<string>(StringComparer.Ordinal);
            Share.AsmStep = AsmLoadShare.AsmStepEnum.None;
            Share.PragmaOnceFiles = new List<FileInfo>();
            Share.PragmaOnceFilesDic = new Dictionary<string, FileInfo>(StringComparer.Ordinal);
            Share.CharMapConverter = new CharMaps.CharMapConverter();
            Share.AsmLists = new List<AsmList>();
            Share.GapByte = assembleOption.GapByte;
            Share.EntryPoint = new AsmDefinedAddress();
            Share.LoadAddress = new AsmDefinedAddress();
            Share.AsmSuperAssembleMode = new AsmSuperAssemble();
            Share.ValidateAssembles = new List<LineDetailItem>();
            Share.CheckLineDetailItemStack = new Stack<LineDetailItemCheck>();

            Scope = new AsmLoadScope();
            Scope.InitializeCollections();
            Scope.IsRegisterLabel = false;
            _cachedOperationSnapshot = null;
        }

        private AsmLoad(AsmOption assembleOption, ISA isa, AsmLoadShare share, AsmLoadScope scope, AsmLoad parentAsmLoad)
        {
            AssembleOption = assembleOption;
            ISA = isa;
            Share = share;
            Scope = scope;
            ParentAsmLoad = parentAsmLoad;
        }

        /// <summary>
        /// 再アセンブル用に内容を初期化します
        /// </summary>
        public void ReAssembleInitialize()
        {
            var asmSuperAssembleMode = this.Share.AsmSuperAssembleMode;
            Share = new AsmLoadShare();
            Share.Errors = new List<ErrorLineItem>();
            Share.LineDetailItemForExpandItem = default;
            Share.AsmORGs = new List<AsmORG>() { new AsmORG() };
            Share.LoadFiles = new Stack<FileInfo>();
            Share.LoadMacros = new Stack<Macro>();
            Share.ListedFiles = new List<FileInfo>();
            Share.ListedFileNamesSet = new HashSet<string>(StringComparer.Ordinal);
            Share.AsmStep = AsmLoadShare.AsmStepEnum.None;
            Share.PragmaOnceFiles = new List<FileInfo>();
            Share.PragmaOnceFilesDic = new Dictionary<string, FileInfo>(StringComparer.Ordinal);
            Share.CharMapConverter = new CharMaps.CharMapConverter();
            Share.AsmLists = new List<AsmList>();
            Share.GapByte = AssembleOption.GapByte;
            Share.EntryPoint = new AsmDefinedAddress();
            Share.LoadAddress = new AsmDefinedAddress();
            Share.AsmSuperAssembleMode = asmSuperAssembleMode;
            Share.ValidateAssembles = new List<LineDetailItem>();
            Share.CheckLineDetailItemStack = new Stack<LineDetailItemCheck>();

            Scope = new AsmLoadScope();
            Scope.InitializeCollections();
            Scope.IsRegisterLabel = false;
            _cachedOperationSnapshot = null;
        }

        /// <summary>
        /// 新しいスコープで処理をする
        /// </summary>
        /// <param name="func"></param>
        public void CreateScope(Action<AsmLoad> func)
        {
            var asmLoad = new AsmLoad(this.AssembleOption, this.ISA, this.Share, this.Scope.CreateScope(), this.ParentAsmLoad);

            func.Invoke(asmLoad);

            this.Scope.Restore(asmLoad.Scope);
        }
        
        /// <summary>
        /// 新しいローカルスコープを作成
        /// </summary>
        /// <param name="globalLabelName"></param>
        /// <param name="labelName"></param>
        /// <param name="func"></param>
        /// <returns></returns>
        public AIValue CreateLocalScope(string globalLabelName, string labelName, Func<AsmLoad, AIValue> func)
        {
            var localScope = this.Scope.CreateLocalScope();
            localScope.GlobalLabelName = globalLabelName;
            localScope.LabelName = labelName;
            localScope.RegisterGlobalLabelName(globalLabelName);
            var asmLoad = new AsmLoad(this.AssembleOption, this.ISA, this.Share, localScope, this);

            return func.Invoke(asmLoad);
        }

        /// <summary>
        /// 新しいスコープを作成する
        /// </summary>
        /// <param name="globalLabelName"></param>
        /// <param name="labelName"></param>
        /// <param name="action"></param>
        public void CreateNewScope(string globalLabelName, string labelName, Action<AsmLoad> action)
        {
            CreateLocalScope(globalLabelName, labelName, localAsmLoad => 
            {
                action.Invoke(localAsmLoad);

                return new AIValue(0, AIValue.ValueInt32TypeEnum.Dec);
            });
        }

        /// <summary>
        /// ラベルの処理を行います
        /// </summary>
        /// <param name="func"></param>
        /// <param name="lineItem"></param>
        /// <returns></returns>
        public LineDetailItem ProcessLabel(Func<LineDetailItem> func, LineItem lineItem)
        {
            // ラベル前処理
            ProcessLabel_Pre(lineItem);

            var lineDetailItem = func.Invoke();

            // ラベル後処理
            ProcessLabel_Post(lineDetailItem);

            return lineDetailItem;
        }

        /// <summary>
        /// ラベルの前処理
        /// </summary>
        /// <param name="lineItem"></param>
        /// <exception cref="ErrorAssembleException"></exception>
        private void ProcessLabel_Pre(LineItem lineItem)
        {
            if (string.IsNullOrEmpty(lineItem.LabelString))
            {
                return;
            }

            var label = new LabelAdr(lineItem.LabelString, this);
            if (label.LabelLevel == Label.LabelLevelEnum.GlobalLabel)
            {
                // ラベルと同じ名前は付けられない
                if (this.Scope.ContainsLabelName(label.LabelFullName))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0017, label.LabelFullName);
                }

                // ネームスペースが変わるときには保存する
                this.Scope.RegisterGlobalLabelName(label.LabelFullName);
                this.Scope.GlobalLabelName = label.GlobalLabelName;
                this.Scope.LabelName = label.LabelName;
                this.Scope.SubLabelName = label.SubLabelName;
            }
            else
            {
                // ネームスペースとと同じ名前は付けられない
                if (label.LabelName != null && this.Scope.ContainsGlobalLabelName(label.LabelName))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0018, label.LabelName);
                }
                this.Scope.LabelName = label.LabelName;
                this.Scope.SubLabelName= label.SubLabelName;
            }
        }

        /// <summary>
        /// ラベルの後処理
        /// </summary>
        /// <param name="lineDetailItem"></param>
        /// <exception cref="ErrorAssembleException"></exception>
        private void ProcessLabel_Post(LineDetailItem lineDetailItem)
        {
            // ラベルを処理する
            if (!string.IsNullOrEmpty(lineDetailItem.LineItem.LabelString))
            {
                var label = default(Label);
                if (lineDetailItem is LineDetailItemEqual lineDetailItemEqual)
                {
                    label = new LabelEqu(lineDetailItemEqual, this);
                    lineDetailItemEqual.EquLabel = label;
                }
                else
                {
                    label = new LabelAdr(lineDetailItem, this);
                }

                if (label.Invalidate)
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0013);
                }

                this.AddLabel(label);
                // ローカルラベルの末尾に「:」がついている場合にはワーニング
                if (lineDetailItem.LineItem.LabelString.StartsWith('.') && 
                    lineDetailItem.LineItem.LabelString.EndsWith(':'))
                {
                    this.AddError(new ErrorLineItem(lineDetailItem.LineItem, Error.ErrorCodeEnum.W9005));
                }
            }
        }

        /// <summary>
        /// ラベルをビルドする（値を確定させる）
        /// </summary>
        public void BuildLabels()
        {
            foreach (var item in this.Scope.Labels.Where(m => m.LabelLevel != Label.LabelLevelEnum.GlobalLabel && m.DataType == Label.DataTypeEnum.None))
            {
                item.BuildLabel();
            }
        }

        /// <summary>
        /// ラベルの重複チェックを行う
        /// </summary>
        public void ValidateLabels()
        {
            var originalLabels = new Dictionary<string, Label>(this.Scope.Labels.Count, StringComparer.OrdinalIgnoreCase);

            foreach (var label in this.Scope.Labels.Where(m => m.LabelLevel != Label.LabelLevelEnum.GlobalLabel))
            {
                if (!originalLabels.TryGetValue(label.LabelFullName, out var originalLabel))
                {
                    // 一致しない場合
                    originalLabels.Add(label.LabelFullName, label);
                }
                else
                {
                    if ((label.LabelType == Label.LabelTypeEnum.Equ || 
                         originalLabel.LabelType == Label.LabelTypeEnum.Equ) &&
                        label.Value.Equals(originalLabel.Value))
                    {
                        // EQUだけ値が一致している場合には、重複をOKにする
                        this.AddError(new ErrorLineItem(label.LineItem, Error.ErrorCodeEnum.I0003, label.LabelFullName));
                    }
                    else
                    {
                        var message = "";
                        if (label.LabelLevel == Label.LabelLevelEnum.SubLabel)
                        {
                            message += "上位ラベルの宣言を確認してください。";
                        }
                        this.AddError(new ErrorLineItem(label.LineItem, Error.ErrorCodeEnum.E0014, new[] { message }));
                    }
                }
            }
        }

        /// <summary>
        /// マクロ関連が閉じられているかを確認する
        /// </summary>
        public void LoadCloseValidate()
        {
            if (this.Share.LineDetailItemForExpandItem is LineDetailItemMacroDefine)
            {
                this.AddError(new ErrorLineItem(this.Share.LineDetailItemForExpandItem.LineItem, Error.ErrorCodeEnum.E3001));
            }

            if (this.Share.LineDetailItemForExpandItem is LineDetailItemRepeat)
            {
                this.AddError(new ErrorLineItem(this.Share.LineDetailItemForExpandItem.LineItem, Error.ErrorCodeEnum.E1011));
            }

            if (this.Share.LineDetailItemForExpandItem is LineDetailItemPreProcConditional)
            {
                this.AddError(new ErrorLineItem(this.Share.LineDetailItemForExpandItem.LineItem, Error.ErrorCodeEnum.E1021));
            }
        }

        /// <summary>
        /// チェック関連が閉じられているかを確認する
        /// </summary>
        public void CheckCloseValidate()
        {
            foreach (var checkLineDetailItem in this.Share.CheckLineDetailItemStack)
            {
                if (checkLineDetailItem is LineDetailItemCheckAlign)
                {
                    this.AddError(new ErrorLineItem(checkLineDetailItem.LineItem, Error.ErrorCodeEnum.E6011));
                }
            }
        }

        /// <summary>
        /// エラーの追加
        /// </summary>
        /// <param name="errorLineItem"></param>
        public void AddError(ErrorLineItem errorLineItem)
        {
            Share.Errors.Add(errorLineItem);
        }

        /// <summary>
        /// 複数エラーの追加
        /// </summary>
        /// <param name="errorLineItems"></param>
        public void AddErrors(IEnumerable<ErrorLineItem> errorLineItems)
        {
            Share.Errors.AddRange(errorLineItems);
        }

        /// <summary>
        /// ラベルの追加
        /// </summary>
        /// <param name="label"></param>
        /// <exception cref="ErrorAssembleException"></exception>
        public void AddLabel(Label label)
        {
            // 同一ラベルチェックはアセンブル後に行う

            if (label.LabelLevel == Label.LabelLevelEnum.GlobalLabel)
            {
                // ラベルと同じ名前は付けられない
                if (this.Scope.ContainsLabelName(label.LabelFullName))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0017, label.LabelFullName);
                }

                // ネームスペースが変わるときには保存する
                this.Scope.RegisterGlobalLabelName(label.LabelFullName);
                this.Scope.GlobalLabelName = label.GlobalLabelName;
                this.Scope.LabelName = label.LabelName;
            }
            else
            {
                // ネームスペースとと同じ名前は付けられない
                if (label.LabelName != null && this.Scope.ContainsGlobalLabelName(label.LabelName))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0018, label.LabelName);
                }
                this.Scope.Labels.Add(label);
                this.Scope.RegisterLabelIndex(label);
                if (label.LabelType == Label.LabelTypeEnum.Equ || label.LabelType == Label.LabelTypeEnum.Adr)
                {
                    this.Scope.LabelName = label.LabelName;
                    this.Scope.SubLabelName = label.SubLabelName;
                }
            }

            this.Scope.IsRegisterLabel |= (label.LabelValueType == Label.LabelValueTypeEnum.Register);
        }

        /// <summary>
        /// ファンクションの追加
        /// </summary>
        /// <param name="function"></param>
        /// <exception cref="ErrorAssembleException"></exception>
        public void AddFunction(Function function)
        {
            var t = this.Scope.Tables;
            t.FunctionsByFullName ??= new Dictionary<string, Function>(StringComparer.OrdinalIgnoreCase);
            if (t.FunctionsByFullName.ContainsKey(function.FullName))
            {
                throw new ErrorAssembleException(Error.ErrorCodeEnum.E4001);
            }
            this.Scope.Functions.Add(function);
            t.FunctionsByFullName.Add(function.FullName, function);
        }

        /// <summary>
        /// マクロの追加
        /// </summary>
        /// <param name="macro"></param>
        /// <exception cref="ErrorAssembleException"></exception>
        public void AddMacro(Macro macro)
        {
            var t = this.Scope.Tables;
            t.MacrosByFullName ??= new Dictionary<string, Macro>(StringComparer.OrdinalIgnoreCase);
            if (t.MacrosByFullName.ContainsKey(macro.FullName))
            {
                throw new ErrorAssembleException(Error.ErrorCodeEnum.E3010);
            }
            this.Scope.Macros.Add(macro);
            t.MacrosByFullName.Add(macro.FullName, macro);
            t.MacrosByShortName ??= new Dictionary<string, List<Macro>>(StringComparer.OrdinalIgnoreCase);
            if (!t.MacrosByShortName.TryGetValue(macro.Name, out var shortList))
            {
                shortList = new List<Macro>();
                t.MacrosByShortName.Add(macro.Name, shortList);
            }
            shortList.Add(macro);
        }

        /// <summary>
        /// ORGにぶら下がる明細を追加
        /// </summary>
        /// <param name="lineDetailItem"></param>
        public void AddLineDetailItem(LineDetailItem lineDetailItem)
        {
            this.Share.AsmORGs.Last().AddLineDetailItem(lineDetailItem);
        }

        /// <summary>
        /// ORGにぶら下がるエラー明細を追加
        /// </summary>
        /// <param name="lineDetailItem"></param>
        public void AddErrorLineDetailItem(LineDetailItem lineDetailItem)
        {
            this.Share.AsmORGs.Last().AddErrorLineDetailItem(lineDetailItem);
        }

        /// <summary>
        /// 読み込みファイルを追加
        /// </summary>
        /// <param name="fileInfo"></param>
        public void AddListedFile(FileInfo fileInfo)
        {
            this.Share.ListedFiles.Add(fileInfo);
            this.Share.ListedFileNamesSet.Add(fileInfo.FullName);
        }

        /// <summary>
        /// AsmORGを追加
        /// </summary>
        /// <param name="asmORG"></param>
        public void AddORG(AsmORG asmORG)
        {
            this.Share.AsmORGs.Add(asmORG);
        }

        /// <summary>
        /// Pragma
        /// </summary>
        /// <param name="fileInfo"></param>
        public void AddPragmaOnceFileInfo(FileInfo fileInfo)
        {
            this.Share.PragmaOnceFiles.Add(fileInfo);
            this.Share.PragmaOnceFilesDic.TryAdd(fileInfo.GetFullNameCaseSensitivity(), fileInfo);
        }

        public bool ListedFileExists(FileInfo fileInfo)
        {
            return this.Share.ListedFileNamesSet.Contains(fileInfo.FullName);
        }

        public void ListedFileClear()
        {
            this.Share.ListedFiles.Clear();
            this.Share.ListedFileNamesSet.Clear();
        }

        public string FindGlobalLabelName(string target)
        {
            var targetAsmLoad = this;

            while (targetAsmLoad != default)
            {
                if (targetAsmLoad.Scope.Tables != null &&
                    targetAsmLoad.Scope.Tables.TryGetGlobalLabelName(target, out var name))
                {
                    return name;
                }
                targetAsmLoad = targetAsmLoad.ParentAsmLoad;
            }
            return default;
        }

        internal bool TryFindSingleLabelFast(string target, out Label foundLabel)
        {
            if (target.Length > 0 && target.IndexOf('.') < 0)
            {
                var targetAsmLoad = this;
                while (targetAsmLoad != default)
                {
                    var s = targetAsmLoad.Scope;
                    var byGlobal = s.Tables?.LabelsByGlobalAndName;
                    if (byGlobal != null &&
                        s.GlobalLabelName != null &&
                        byGlobal.TryGetValue(s.GlobalLabelName, out var simpleDic) &&
                        simpleDic.TryGetValue(target, out foundLabel))
                    {
                        return true;
                    }
                    targetAsmLoad = targetAsmLoad.ParentAsmLoad;
                }
                foundLabel = default;
                return true; // ドット無しは曖昧複数ヒットになり得ないため確定（foundLabel == null で未定義確定）
            }

            foundLabel = default;
            return false;
        }

        public Label[] FindLabels(string target)
        {
            if (TryFindSingleLabelFast(target, out var fastLabel))
            {
                return fastLabel != null ? new[] { fastLabel } : Array.Empty<Label>();
            }

            try
            {
                if (target.StartsWith(".@@", StringComparison.Ordinal))
                {
                    var targetAsmLoad = this;
                    while (targetAsmLoad != default)
                    {
                        var anonDic = targetAsmLoad.Scope.Tables?.AnonLabelsByGlobal;
                        if (anonDic != null &&
                            targetAsmLoad.Scope.GlobalLabelName != null &&
                            anonDic.TryGetValue(targetAsmLoad.Scope.GlobalLabelName, out var anonLabels) &&
                            anonLabels.Count > 0)
                        {
                            return anonLabels.ToArray();
                        }
                        targetAsmLoad = targetAsmLoad.ParentAsmLoad;
                    }
                }
                else
                {
                    // 完全一致を取得
                    var targetAsmLoad = this;
                    while (targetAsmLoad != default)
                    {
                        var fullDic = targetAsmLoad.Scope.Tables?.LabelsByFullName;
                        if (fullDic != null && fullDic.Count > 0)
                        {
                            var labelFullName = Label.GetLabelFullName(target, targetAsmLoad);
                            if (fullDic.TryGetValue(labelFullName, out var label))
                            {
                                return new[] { label };
                            }
                        }
                        else
                        {
                            // ラベルが存在しないスコープでも指定名の構文検証（ABC..GHI 等）は必要なら通す
                            _ = Label.GetLabelFullName(target, targetAsmLoad);
                        }
                        targetAsmLoad = targetAsmLoad.ParentAsmLoad;
                    }
                }
                // テンポラリーラベルを処理
                if (target.StartsWith(".@", StringComparison.Ordinal))
                {
                    // .@のみの指定の場合
                    {
                        var targetAsmLoad = this;
                        target = $"{targetAsmLoad.Scope.LabelName}.{target}";
                        while (targetAsmLoad != default)
                        {
                            var fullDic = targetAsmLoad.Scope.Tables?.LabelsByFullName;
                            if (fullDic != null && fullDic.Count > 0)
                            {
                                var labelFullName = Label.GetLabelFullName(target, targetAsmLoad);
                                if (fullDic.TryGetValue(labelFullName, out var label))
                                {
                                    return new[] { label };
                                }
                            }
                            targetAsmLoad = targetAsmLoad.ParentAsmLoad;
                        }
                    }

                    // 曖昧ラベルの場合
                    {
                        var targetAsmLoad = this;
                        while (targetAsmLoad != default)
                        {
                            var tmpDic = targetAsmLoad.Scope.Tables?.TmpLabelsByKey;
                            if (tmpDic != null && tmpDic.Count > 0)
                            {
                                var labelFullName = Label.GetLabelFullName(target, targetAsmLoad);
                                var labelNames = labelFullName.Split('.');
                                var tmpKey = $"{labelNames[0]}.{labelNames[1]}.{labelNames[3]}";
                                if (tmpDic.TryGetValue(tmpKey, out var tmpLabels) &&
                                    tmpLabels.Count > 0)
                                {
                                    return tmpLabels.ToArray();
                                }
                            }
                            targetAsmLoad = targetAsmLoad.ParentAsmLoad;
                        }
                    }
                }

                return Array.Empty<Label>();
            }
            catch (ErrorAssembleException)
            {
                throw;
            }
            catch
            {
                return Array.Empty<Label>();
            }
        }

        public Label FindLabel(string target)
        {
            var labels = FindLabels(target);
            if (labels.Count() > 1)
            {
                if (labels.Any(m => m.LabelLevel == Label.LabelLevelEnum.AnonLabel))
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0012);
                }
                else
                {
                    throw new ErrorAssembleException(Error.ErrorCodeEnum.E0008, string.Join(", ", labels.Select(m => m.LabelShortName)));
                }
            }
            return labels.FirstOrDefault();

        }

        public Label FindLabelForRegister(string target)
        {
            try
            {
                while (true)
                {
                    var lable = FindLabel(target);
                    if (lable == default)
                    {
                        return default;
                    }
                    if (lable.LabelValueType == Label.LabelValueTypeEnum.Register)
                    {
                        return lable;
                    }
                    if (target == lable.ValueString)
                    {
                        return default;
                    }

                    target = lable.ValueString;
                }
            }
            catch
            {
                return default;
            }
        }

        public Function FindFunction(string target)
        {
            var targetAsmLoad = this;

            while (targetAsmLoad != default)
            {
                var funcDic = targetAsmLoad.Scope.Tables?.FunctionsByFullName;
                if (funcDic != null && funcDic.Count > 0)
                {
                    var longFunctionName = Function.GetFunctionFullName(target, targetAsmLoad);
                    if (funcDic.TryGetValue(longFunctionName, out var function))
                    {
                        return function;
                    }
                }
                targetAsmLoad = targetAsmLoad.ParentAsmLoad;
            }
            return default;
        }

        public Macro[] FindMacros(string target)
        {
            var targetAsmLoad = this;
            var macroIndex = target.IndexOf('.');
            var shortMacroName = macroIndex == -1 ? target : target.Substring(0, macroIndex);

            while (targetAsmLoad != default)
            {
                var shortDic = targetAsmLoad.Scope.Tables?.MacrosByShortName;
                if (shortDic != null && shortDic.TryGetValue(shortMacroName, out var macros))
                {
                    return macros.ToArray();
                }
                return Array.Empty<Macro>();
            }
            return default;
        }

        public Macro FindMacro(string target)
        {
            var targetAsmLoad = this;

            while (targetAsmLoad != default)
            {
                var macroDic = targetAsmLoad.Scope.Tables?.MacrosByFullName;
                if (macroDic != null && macroDic.Count > 0)
                {
                    var longMacroName = Macro.GetMacroFullName(target, targetAsmLoad);
                    if (macroDic.TryGetValue(longMacroName, out var macro))
                    {
                        return macro;
                    }
                }
                targetAsmLoad = targetAsmLoad.ParentAsmLoad;
            }
            return default;
        }

        /// <summary>
        /// 出力のスペース領域を埋める
        /// </summary>
        /// <param name="fromOutputAddress"></param>
        /// <param name="toOutputAddress"></param>
        /// <param name="stream"></param>
        /// <exception cref="NotSupportedException"></exception>
        public void OutputORGSpace(ref UInt32 fromOutputAddress, UInt32 toOutputAddress, Stream stream)
        {
            var outputAddress = fromOutputAddress;
            var asmORGs = this.Share.AsmORGs.OrderBy(m => m.OutputAddress).ToList();
            var startORG = asmORGs.Where(m => m.OutputAddress <= outputAddress).OrderBy(m => m.OutputAddress).LastOrDefault();
            var endORG = asmORGs.Where(m => m.OutputAddress <= toOutputAddress).OrderBy(m => m.OutputAddress).LastOrDefault();
            var startIndex = asmORGs.IndexOf(startORG);
            var endIndex = asmORGs.IndexOf(endORG);

            if (startIndex == -1 || endIndex == -1)
            {
                throw new NotSupportedException();
            }

            for (var index = startIndex; index <= endIndex; index++)
            {
                var length = default(UInt32);
                if (index < endIndex)
                {
                    length = asmORGs[index + 1].OutputAddress.Value - outputAddress;
                }
                else
                {
                    length = toOutputAddress - outputAddress;

                }
                var bytes = Enumerable.Repeat<byte>(asmORGs[index].FillByte, (int)length).ToArray();
                stream.Write(bytes, 0, bytes.Length);
                outputAddress += length;
            }

            fromOutputAddress = outputAddress;
        }

        public FileInfo FindPramgaOnceFile(FileInfo fileInfo)
        {
            return this.Share.PragmaOnceFilesDic.TryGetValue(fileInfo.GetFullNameCaseSensitivity(), out var found) ? found : default;
        }


        public AsmEnum.EncodeModeEnum GetEncodMode(FileInfo fileInfo)
        {
            var encodeMode =　AssembleOption.InputEncodeMode;
            if (encodeMode == AsmEnum.EncodeModeEnum.AUTO)
            {
                encodeMode = AssembleOption.CheckEncodeMode(fileInfo);
            }
            return encodeMode;
        }

        public System.Text.Encoding GetInputEncoding(AsmEnum.EncodeModeEnum encodeMode)
        {
            if (encodeMode == AsmEnum.EncodeModeEnum.AUTO)
            {
                throw new ArgumentException("encodeMode:AUTOは指定できません");
            }

            var encoding = GetEncoding(encodeMode);

            return encoding;
        }

        /// <summary>
        /// エンコードモードにしたがって、.NETのEncodingを返す
        /// </summary>
        /// <param name="encodeMode"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public static System.Text.Encoding GetEncoding(AsmEnum.EncodeModeEnum encodeMode)
        {
            var encoding = encodeMode switch
            {
                AsmEnum.EncodeModeEnum.UTF_8 => AIEncode.GetEncodingUTF8(),
                AsmEnum.EncodeModeEnum.SHIFT_JIS => AIEncode.GetEncodingSJIS(),
                _ => throw new NotImplementedException()
            };

            return encoding;
        }

        /// <summary>
        /// アウトプットモードのファイルタイプを返す
        /// </summary>
        /// <param name="outputMode"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public static AsmEnum.FileDataTypeEnum GetFileType(AsmEnum.FileTypeEnum fileType)
        {
            var dataType = fileType switch
            {
                AsmEnum.FileTypeEnum.BIN => AsmEnum.FileDataTypeEnum.Binary,
                AsmEnum.FileTypeEnum.HEX => AsmEnum.FileDataTypeEnum.Text,
                AsmEnum.FileTypeEnum.T88 => AsmEnum.FileDataTypeEnum.Binary,
                AsmEnum.FileTypeEnum.CMT => AsmEnum.FileDataTypeEnum.Binary,
                AsmEnum.FileTypeEnum.MZT => AsmEnum.FileDataTypeEnum.Binary,
                AsmEnum.FileTypeEnum.LST => AsmEnum.FileDataTypeEnum.Text,
                AsmEnum.FileTypeEnum.SYM => AsmEnum.FileDataTypeEnum.Text,
                AsmEnum.FileTypeEnum.EQU => AsmEnum.FileDataTypeEnum.Text,
                AsmEnum.FileTypeEnum.DBG => AsmEnum.FileDataTypeEnum.Text,
                AsmEnum.FileTypeEnum.TAG => AsmEnum.FileDataTypeEnum.Text,
                _ => throw new NotImplementedException()
            };

            return dataType;
        }

        /// <summary>
        /// CharMapConverter.IsContains
        /// </summary>
        /// <param name="map"></param>
        /// <returns></returns>
        public bool CharMapConverter_IsContains(string map)
        {
            return this.Share.CharMapConverter.IsContains(map);
        }

        /// <summary>
        /// CharMapConverter.ReadCharMapFromResource
        /// </summary>
        /// <param name="map"></param>
        public void CharMapConverter_ReadCharMapFromResource(string map)
        {
            this.Share.CharMapConverter.ReadCharMapFromResource(map, this);
        }

        /// <summary>
        /// CharMapConverter.ConvertToBytes
        /// </summary>
        /// <param name="map"></param>
        /// <param name="target"></param>
        /// <returns></returns>
        public byte[] CharMapConverter_ConvertToBytes(string map, string target)
        {
            return this.Share.CharMapConverter.ConvertToBytes(map, target);
        }

        /// <summary>
        /// CharMapConverter.ReadCharMapFromFile
        /// </summary>
        /// <param name="map"></param>
        /// <param name="filePath"></param>
        public void CharMapConverter_ReadCharMapFromFile(string map, FileInfo fileInfo)
        {
            this.Share.CharMapConverter.ReadCharMapFromFile(map, fileInfo, this);
        }

        /// <summary>
        /// エラーをリストに関連付ける
        /// </summary>
        public void AssociateError()
        {
            //Share.Errors
            foreach (var error in Share.Errors)
            {
                error.AssociateErrorLineItem();
            }
        }

        /// <summary>
        /// 同じエラーを持っているか確認する
        /// </summary>
        public bool HasSameError(ErrorLineItem errorListItem)
        {
            return this.Share.Errors.Any(m => m.ErrorCode == errorListItem.ErrorCode &&
                                              m.LineItem.LineString == errorListItem.LineItem.LineString &&
                                              m.LineItem.LineIndex == errorListItem.LineItem.LineIndex &&
                                             (m.LineItem?.FileInfo.FullName ?? "") == (errorListItem.LineItem?.FileInfo.FullName ?? ""));
        }

        /// <summary>
        /// ValidateAssembleの追加
        /// </summary>
        /// <param name="alignBlock"></param>
        public void AddValidateAssembles(LineDetailItem lineDetailItem)
        {
            Share.ValidateAssembles.Add(lineDetailItem);
        }

    }
}
