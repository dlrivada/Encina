```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       6.568 μs |       0.1223 μs |     0.0067 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.91 |
| EncinaRefitCall_Batch10     |      22.721 μs |       1.4869 μs |     0.0815 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.91 |
| DirectRefitCall_Baseline    |  21,179.765 μs |  34,760.8823 μs | 1,905.3613 μs | 1.000 |    0.00 |    3 |      - |   9.77 KB |        1.00 |
| DirectRefitCall_Batch10     |  49,635.940 μs | 135,118.1117 μs | 7,406.2797 μs | 2.356 |    0.35 |    4 |      - |  95.67 KB |        9.80 |
| DirectRefitCall_Sequential5 | 112,566.051 μs |  49,629.1167 μs | 2,720.3394 μs | 5.342 |    0.41 |    5 |      - |  49.75 KB |        5.09 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
