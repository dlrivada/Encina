```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.83 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       702.59 ns |      59.559 ns |     63.728 ns |       691.86 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        48.69 ns |       0.046 ns |      0.051 ns |        48.70 ns |     0.07 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.47 ns |       0.032 ns |      0.037 ns |        16.47 ns |     0.02 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,419,343.88 ns |  30,304.319 ns | 34,898.499 ns | 5,409,621.52 ns | 7,771.98 |   672.11 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       936.41 ns |  11,636.990 ns |    637.863 ns |       600.74 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        46.93 ns |       0.395 ns |      0.022 ns |        46.94 ns |     0.06 |     0.03 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        16.78 ns |       0.412 ns |      0.023 ns |        16.78 ns |     0.02 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,370,300.85 ns | 903,697.045 ns | 49,534.685 ns | 5,358,099.40 ns | 7,387.27 | 3,166.33 |      - |  209572 B |    1,455.36 |
