```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       666.64 ns |      73.202 ns |     78.326 ns |       663.49 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        47.23 ns |       0.121 ns |      0.135 ns |        47.18 ns |     0.07 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.60 ns |       0.034 ns |      0.039 ns |        16.60 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,390,871.41 ns |  29,149.419 ns | 33,568.515 ns | 5,391,519.66 ns | 8,191.02 |   924.76 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       890.53 ns |  12,380.990 ns |    678.644 ns |       517.57 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.96 ns |       2.303 ns |      0.126 ns |        48.01 ns |     0.07 |     0.03 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        17.01 ns |       0.683 ns |      0.037 ns |        17.03 ns |     0.03 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,469,911.21 ns | 945,325.106 ns | 51,816.459 ns | 5,476,223.27 ns | 8,409.33 | 3,873.30 |      - |  209572 B |    1,455.36 |
