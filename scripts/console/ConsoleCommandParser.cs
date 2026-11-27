using System.Text;

// 解析结果与解析器放在同一文件，体量很小。
#pragma warning disable MA0048

namespace Bladesmith2048.scripts.console;

/// <summary>一个命令行 token 及其在原始输入中的位置。</summary>
/// <param name="Text">去引号、去转义后的文本。</param>
/// <param name="Start">在原始输入中的起始下标。</param>
/// <param name="Length">在原始输入中占用的长度（包含引号）。</param>
/// <param name="Quoted">是否包含引号。</param>
public readonly record struct ConsoleToken(string Text, int Start, int Length, bool Quoted);

/// <summary>
///     极简命令行解析器：按空白分词，支持单/双引号与反斜杠转义。
/// </summary>
public sealed class ConsoleCommandParser
{
    /// <summary>把输入拆成 token；不执行任何命令。</summary>
    public IReadOnlyList<ConsoleToken> Tokenize(string input)
    {
        var tokens = new List<ConsoleToken>();
        var index = 0;

        while (index < input.Length)
        {
            while (index < input.Length && char.IsWhiteSpace(input[index]))
                index++;

            if (index >= input.Length)
                break;

            tokens.Add(ReadToken(input, ref index));
        }

        return tokens;
    }

    private static ConsoleToken ReadToken(string input, ref int index)
    {
        var start = index;
        var quoted = false;
        var builder = new StringBuilder();

        while (index < input.Length)
        {
            var current = input[index];
            if (char.IsWhiteSpace(current))
                break;

            if (current == '\\' && index + 1 < input.Length)
            {
                builder.Append(input[index + 1]);
                index += 2;
                continue;
            }

            if (current is '"' or '\'')
            {
                quoted = true;
                var quote = current;
                index++;

                while (index < input.Length && input[index] != quote)
                {
                    if (input[index] == '\\' && index + 1 < input.Length)
                    {
                        builder.Append(input[index + 1]);
                        index += 2;
                    }
                    else
                    {
                        builder.Append(input[index]);
                        index++;
                    }
                }

                if (index < input.Length)
                    index++;

                continue;
            }

            builder.Append(current);
            index++;
        }

        return new ConsoleToken(builder.ToString(), start, index - start, quoted);
    }
}

#pragma warning restore MA0048
