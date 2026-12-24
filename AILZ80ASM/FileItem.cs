using AILZ80ASM.AILight;
using AILZ80ASM.Assembler;
using AILZ80ASM.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AILZ80ASM
{
    public class FileItem
    {
        private AsmLoad AssembleLoad { get; set; }
        //private AsmBin AssembleBin { get; set; }
        private AsmEnum.EncodeModeEnum EncodeMode { get; set; }
        public FileInfo FileInfo { get; private set; }
        public List<LineItem> Items { get; private set; } = new List<LineItem>();

        public FileItem(FileInfo fileInfo, AsmLoad asmLoad)
        {
            // 重複読み込みチェック
            if (asmLoad.Share.LoadFiles.Any(m => m.GetFullNameCaseSensitivity() == fileInfo.GetFullNameCaseSensitivity()))
            {
                throw new ErrorAssembleException(Error.ErrorCodeEnum.E2003, fileInfo.Name);
            }

            AssembleLoad = asmLoad;
            FileInfo = fileInfo;

            // Pramgaチェック
            if (asmLoad.FindPramgaOnceFile(fileInfo) != default)
            {
                return;
            }

            // スタックに読み込みファイルを積む
            asmLoad.Share.LoadFiles.Push(fileInfo);

            var encodeMode = asmLoad.GetEncodMode(fileInfo);
            EncodeMode = encodeMode;

            using var streamReader = new StreamReader(fileInfo.FullName, asmLoad.GetInputEncoding(encodeMode));
            
            Read(streamReader);
            streamReader.Close();

            asmLoad.Share.LoadFiles.Pop();

        }

        private void Read(StreamReader streamReader)
        {
            string line;
            var lineIndex = 1;

            while ((line = streamReader.ReadLine()) != default(string))
            {
                var item = new LineItem(line, lineIndex, FileInfo);
                lineIndex++;
                try
                {
                    item.CreateLineDetailItem(AssembleLoad);
                    Items.Add(item);
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }

        }

        /// <summary>
        /// マクロその他命令の展開
        /// </summary>
        /// <param name="macros"></param>
        public void ExpansionItem()
        {
            foreach (var item in Items)
            {
                try
                {
                    item.ExpansionItem();
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }
        }

        internal bool HasBinResult => Items.Any(m => m.HasBinResult);

        internal void AppendBinResults(List<AsmResult> asmResults)
        {
            foreach (var item in Items)
            {
                try
                {
                    item.AppendBinResults(asmResults);
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }
        }

        public AsmResult[] BinResults
        {
            get
            {
                var asmResults = new List<AsmResult>();
                AppendBinResults(asmResults);
                return asmResults.ToArray();
            }
        }

        internal void AppendLists(List<AsmList> lists)
        {
            if (this.AssembleLoad.ListedFileExists(this.FileInfo))
            {
                return;
            }

            this.AssembleLoad.AddListedFile(this.FileInfo);

            foreach (var item in Items)
            {
                try
                {
                    item.AppendLists(lists);
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }

            lists.Add(AsmList.CreateFileInfoEOF(FileInfo, EncodeMode));
        }

        public AsmList[] Lists
        {
            get
            {
                if (this.AssembleLoad.ListedFileExists(this.FileInfo))
                {
                    return Array.Empty<AsmList>();
                }

                var lists = new List<AsmList>();
                AppendLists(lists);
                return lists.ToArray();
            }
        }

        public void Assemble()
        {
            // アセンブルを実行する
            foreach (var item in Items)
            {
                try
                {
                    item.Assemble();
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }
        }

        public void PreAssemble(ref AsmAddress address)
        {
            foreach (var item in Items)
            {
                try
                {
                    item.PreAssemble(ref address);
                }
                catch (ErrorAssembleException ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, ex));
                }
                catch (ErrorLineItemException ex)
                {
                    AssembleLoad.AddError(ex.ErrorLineItem);
                }
                catch (Exception ex)
                {
                    AssembleLoad.AddError(new ErrorLineItem(item, new ErrorAssembleException(Error.ErrorCodeEnum.E0000, ex.Message)));
                }
            }
        }

        /// <summary>
        /// リストファイルを保存
        /// </summary>
        /// <param name="stream"></param>
        public void SaveList(StreamWriter streamWriter, ref int lineIndex)
        {
            var lists = new List<AsmList>(Items.Count + 16);
            AppendLists(lists);
            var listMode = AssembleLoad.AssembleOption.ListMode;
            var tabSize = AssembleLoad.AssembleOption.TabSize;
            var omitBin = AssembleLoad.AssembleOption.ListOmitBinaryFile;
            var asmLists = AssembleLoad.Share.AsmLists;
            if (asmLists.Capacity < asmLists.Count + lists.Count)
            {
                asmLists.Capacity = asmLists.Count + lists.Count;
            }

            for (int i = 0; i < lists.Count; i++)
            {
                var list = lists[i];
                if (list == null)
                {
                    streamWriter.WriteLine();
                }
                else
                {
                    list.WriteTo(streamWriter, listMode, tabSize, omitBin);
                    list.OutputLineIndex = lineIndex;
                    asmLists.Add(list);
                    lineIndex += list.OutputLineCount;
                }
            }
        }
    }
}
