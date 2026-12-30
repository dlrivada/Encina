```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       644.67 ns |      83.720 ns |     89.579 ns |       655.19 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        48.70 ns |       0.071 ns |      0.078 ns |        48.71 ns |     0.08 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.59 ns |       0.061 ns |      0.070 ns |        16.56 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,374,516.32 ns |  22,435.762 ns | 25,837.057 ns | 5,374,354.01 ns | 8,487.48 | 1,130.14 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       909.12 ns |  11,991.578 ns |    657.299 ns |       576.08 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.09 ns |       0.868 ns |      0.048 ns |        47.10 ns |     0.07 |     0.03 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        17.12 ns |       0.533 ns |      0.029 ns |        17.11 ns |     0.03 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,439,967.44 ns | 543,461.820 ns | 29,788.976 ns | 5,445,480.07 ns | 7,974.69 | 3,615.18 |      - |  209572 B |    1,455.36 |
