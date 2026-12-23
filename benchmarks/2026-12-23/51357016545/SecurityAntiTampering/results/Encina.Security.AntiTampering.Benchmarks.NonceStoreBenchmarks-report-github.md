```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       919.21 ns |      83.276 ns |     81.789 ns |       948.98 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        57.07 ns |       0.242 ns |      0.259 ns |        56.94 ns |     0.06 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        24.73 ns |       0.113 ns |      0.130 ns |        24.67 ns |     0.03 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,365,421.89 ns |  14,707.805 ns | 16,937.530 ns | 5,368,967.23 ns | 5,885.61 |   568.04 | 7.8125 |      - |  209580 B |    1,455.42 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,121.48 ns |  13,212.006 ns |    724.195 ns |       731.85 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        59.11 ns |       5.295 ns |      0.290 ns |        59.11 ns |     0.07 |     0.03 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        24.19 ns |       0.566 ns |      0.031 ns |        24.20 ns |     0.03 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,362,582.59 ns | 390,030.426 ns | 21,378.884 ns | 5,364,887.12 ns | 6,002.00 | 2,460.79 | 7.8125 |      - |  209580 B |    1,455.42 |
