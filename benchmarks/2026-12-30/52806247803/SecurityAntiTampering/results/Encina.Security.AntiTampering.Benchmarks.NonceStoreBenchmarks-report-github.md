```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       923.92 ns |     115.906 ns |    124.018 ns |       927.88 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        56.98 ns |       0.163 ns |      0.188 ns |        56.91 ns |     0.06 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        24.33 ns |       0.178 ns |      0.191 ns |        24.26 ns |     0.03 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,336,565.28 ns |   8,967.309 ns | 10,326.767 ns | 5,335,192.91 ns | 5,872.41 |   752.47 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,088.94 ns |  13,192.503 ns |    723.126 ns |       707.18 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        57.58 ns |       4.613 ns |      0.253 ns |        57.59 ns |     0.07 |     0.03 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        24.60 ns |       2.247 ns |      0.123 ns |        24.67 ns |     0.03 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,338,852.86 ns | 217,724.282 ns | 11,934.203 ns | 5,343,984.62 ns | 6,237.07 | 2,620.64 | 7.8125 |      - |  209580 B |    1,455.42 |
