```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       941.32 ns |      91.049 ns |     89.422 ns |       966.38 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        47.57 ns |       0.110 ns |      0.122 ns |        47.51 ns |     0.05 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        19.74 ns |       0.116 ns |      0.134 ns |        19.66 ns |     0.02 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,332,038.83 ns |  18,558.926 ns | 20,628.197 ns | 5,330,444.45 ns | 5,716.32 |   567.92 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,113.71 ns |  13,905.956 ns |    762.232 ns |       704.23 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        51.82 ns |       2.766 ns |      0.152 ns |        51.91 ns |     0.06 |     0.03 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        19.58 ns |       0.151 ns |      0.008 ns |        19.58 ns |     0.02 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,284,088.48 ns | 381,676.432 ns | 20,920.973 ns | 5,289,689.86 ns | 6,121.00 | 2,620.38 | 7.8125 |      - |  209572 B |    1,455.36 |
