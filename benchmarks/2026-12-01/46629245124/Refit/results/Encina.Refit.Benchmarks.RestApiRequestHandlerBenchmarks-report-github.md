```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.711 μs |      0.4353 μs |     0.0239 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.96 |
| EncinaRefitCall_Batch10     |     17.523 μs |      7.4594 μs |     0.4089 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        2.00 |
| DirectRefitCall_Baseline    | 15,914.623 μs |  6,740.2016 μs |   369.4532 μs | 1.000 |    0.00 |    3 |      - |   9.19 KB |        1.00 |
| DirectRefitCall_Batch10     | 18,912.291 μs |  3,291.5686 μs |   180.4220 μs | 1.189 |    0.03 |    3 |      - |  95.26 KB |       10.37 |
| DirectRefitCall_Sequential5 | 81,566.087 μs | 65,914.5634 μs | 3,612.9997 μs | 5.127 |    0.22 |    4 |      - |  53.23 KB |        5.79 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
