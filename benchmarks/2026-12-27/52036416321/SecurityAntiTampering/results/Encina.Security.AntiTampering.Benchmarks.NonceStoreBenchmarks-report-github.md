```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error         | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|--------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       619.96 ns |     73.486 ns |     78.629 ns |       631.47 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        49.44 ns |      0.078 ns |      0.090 ns |        49.46 ns |     0.08 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.97 ns |      0.023 ns |      0.027 ns |        16.97 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,432,032.01 ns | 39,032.192 ns | 44,949.530 ns | 5,422,213.94 ns | 8,907.43 | 1,193.03 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |               |               |                 |          |          |        |           |             |
| Add         | MediumRun  | 15             | 2           | 10          |       643.49 ns |     49.854 ns |     69.889 ns |       642.49 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | MediumRun  | 15             | 2           | 10          |        46.94 ns |      0.024 ns |      0.036 ns |        46.93 ns |     0.07 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | MediumRun  | 15             | 2           | 10          |        16.75 ns |      0.096 ns |      0.141 ns |        16.65 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | MediumRun  | 15             | 2           | 10          | 5,443,889.85 ns | 31,845.912 ns | 47,665.466 ns | 5,451,847.77 ns | 8,554.43 |   898.00 |      - |  209572 B |    1,455.36 |
