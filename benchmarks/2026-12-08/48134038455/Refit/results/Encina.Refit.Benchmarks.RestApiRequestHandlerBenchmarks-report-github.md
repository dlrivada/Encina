```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.66 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |      ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.780 μs |      0.5736 μs |     0.0314 μs |  0.001 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |      21.913 μs |      7.1810 μs |     0.3936 μs |  0.002 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.95 |
| DirectRefitCall_Baseline    |   9,425.412 μs |  5,234.4996 μs |   286.9206 μs |  1.000 |    0.00 |    3 |      - |   9.44 KB |        1.00 |
| DirectRefitCall_Batch10     |  25,542.527 μs | 14,224.7773 μs |   779.7080 μs |  2.712 |    0.10 |    4 |      - |  95.72 KB |       10.14 |
| DirectRefitCall_Sequential5 | 112,099.437 μs | 60,692.9959 μs | 3,326.7879 μs | 11.901 |    0.44 |    5 |      - |  46.76 KB |        4.95 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
