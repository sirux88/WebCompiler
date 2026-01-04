using NUglify;
using NUglify.JavaScript;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using WebCompiler.Configuration.Settings;

namespace WebCompiler.Compile
{
    public class JavascriptMinifier : Minifier
    {
        private readonly JavaScriptMinifySettings settings;

        public JavascriptMinifier(JavaScriptMinifySettings settings)
        {
            this.settings = settings;
        }
        public override CompilerResult Compile(List<(string File, bool Created)> file_sequence)
        {
            var file = file_sequence.Last().File;
            var output_file = GetMinFileName(file);
            if (File.Exists(output_file) && new FileInfo(file).LastWriteTimeUtc < new FileInfo(output_file).LastWriteTimeUtc)
            {
                return new CompilerResult
                {
                    OutputFile = output_file
                };
            }
            var content = File.ReadAllText(file, Encoding);

            UglifyResult minifiedJs;
            try
            {
                CodeSettings s = settings;

                var stringBuilder = new StringBuilder();

                using (var tw = new StringWriter(stringBuilder))
                {
                    var sourcemap = new V3SourceMap(tw);
                    sourcemap.StartPackage(file, file + ".map");
                    s.SymbolsMap = sourcemap;
                    
                    minifiedJs = Uglify.Js(content, s);

                    sourcemap.EndPackage();
                    sourcemap.Dispose();
                }

                File.WriteAllText(Path.Combine(Path.GetDirectoryName(output_file), file + ".map"), stringBuilder.ToString());

            }
            catch (Exception e)
            {
                return new CompilerResult
                {
                    Errors = new List<CompilerError>
                    {
                        new CompilerError
                        {
                            FileName = file,
                            Message = e.Message
                        }
                    }
                };
            }

            if (minifiedJs.Errors != null && minifiedJs.Errors.Any())
            {
                return new CompilerResult
                {
                    Errors = minifiedJs.Errors.Select(e => new CompilerError
                    {
                        ColumnNumber = e.StartColumn,
                        FileName = file,
                        IsWarning = !e.IsError,
                        LineNumber = e.StartLine,
                        Message = e.Message
                    }).ToList()
                };
            }

            var created = ReplaceIfNewer(output_file, minifiedJs.Code);

            return new CompilerResult
            {
                OutputFile = output_file,
                Created = created
            };
        }
    }
}