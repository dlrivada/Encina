```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error         | StdDev       | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|-------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |           NA |      ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      10.10 μs |      4.818 μs |     0.264 μs |  0.000 |    0.00 |    1 | 0.1068 |   8.83 KB |        0.97 |
| EncinaRefitCall_Batch10     |      26.25 μs |      8.253 μs |     0.452 μs |  0.001 |    0.00 |    2 | 0.2136 |  18.42 KB |        2.02 |
| DirectRefitCall_Baseline    |  23,736.02 μs |  8,509.912 μs |   466.457 μs |  1.000 |    0.00 |    3 |      - |   9.14 KB |        1.00 |
| DirectRefitCall_Batch10     | 124,030.70 μs | 45,392.823 μs | 2,488.134 μs |  5.227 |    0.13 |    4 |      - |  94.52 KB |       10.34 |
| DirectRefitCall_Sequential5 | 492,826.61 μs | 93,196.262 μs | 5,108.402 μs | 20.768 |    0.40 |    5 |      - |  48.65 KB |        5.32 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
