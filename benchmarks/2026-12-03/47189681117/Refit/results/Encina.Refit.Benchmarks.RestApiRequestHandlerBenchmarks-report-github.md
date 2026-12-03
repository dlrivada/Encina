```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.389 μs |       0.7720 μs |     0.0423 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |     27.445 μs |       1.7084 μs |     0.0936 μs | 0.001 |    0.00 |    2 | 0.2136 |   18.4 KB |        1.95 |
| DirectRefitCall_Batch10     | 40,409.401 μs |  12,487.4889 μs |   684.4814 μs | 0.961 |    0.02 |    3 |      - |  95.56 KB |       10.12 |
| DirectRefitCall_Baseline    | 42,069.685 μs |  10,553.4704 μs |   578.4713 μs | 1.000 |    0.00 |    3 |      - |   9.44 KB |        1.00 |
| DirectRefitCall_Sequential5 | 99,311.690 μs | 137,633.5902 μs | 7,544.1615 μs | 2.361 |    0.16 |    4 |      - |  46.73 KB |        4.95 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
