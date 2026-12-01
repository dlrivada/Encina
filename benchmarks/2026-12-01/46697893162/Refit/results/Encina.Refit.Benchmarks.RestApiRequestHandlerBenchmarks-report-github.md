```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.758 μs |      0.6010 μs |     0.0329 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |      21.778 μs |      4.7502 μs |     0.2604 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.95 |
| DirectRefitCall_Baseline    |  42,902.981 μs |  7,472.6462 μs |   409.6010 μs | 1.000 |    0.00 |    3 |      - |   9.43 KB |        1.00 |
| DirectRefitCall_Batch10     | 131,248.504 μs |  7,350.8221 μs |   402.9234 μs | 3.059 |    0.03 |    4 |      - |  96.68 KB |       10.25 |
| DirectRefitCall_Sequential5 | 208,786.792 μs | 80,208.2167 μs | 4,396.4830 μs | 4.867 |    0.10 |    5 |      - |     58 KB |        6.15 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
