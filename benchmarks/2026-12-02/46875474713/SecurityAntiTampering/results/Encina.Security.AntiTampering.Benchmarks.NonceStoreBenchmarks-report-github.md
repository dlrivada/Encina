```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.74 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       632.35 ns |      69.331 ns |     74.183 ns |       620.07 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        46.95 ns |       0.076 ns |      0.087 ns |        46.93 ns |     0.08 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.95 ns |       0.039 ns |      0.044 ns |        16.95 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,371,346.34 ns |  26,822.259 ns | 30,888.553 ns | 5,372,948.91 ns | 8,599.19 |   929.27 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       901.80 ns |  13,749.603 ns |    753.662 ns |       483.18 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.33 ns |       2.446 ns |      0.134 ns |        47.31 ns |     0.08 |     0.04 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        16.98 ns |       0.939 ns |      0.051 ns |        16.99 ns |     0.03 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,473,386.20 ns | 494,632.854 ns | 27,112.496 ns | 5,468,719.33 ns | 8,856.65 | 4,340.61 |      - |  209572 B |    1,455.36 |
