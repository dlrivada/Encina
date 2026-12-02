```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.752 μs |      2.014 μs |     0.1104 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.81 |
| EncinaRefitCall_Batch10     |     17.382 μs |      8.757 μs |     0.4800 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.70 |
| DirectRefitCall_Baseline    | 17,274.596 μs | 21,794.810 μs | 1,194.6471 μs | 1.000 |    0.00 |    3 |      - |   10.8 KB |        1.00 |
| DirectRefitCall_Batch10     | 21,862.197 μs | 15,413.809 μs |   844.8829 μs | 1.270 |    0.09 |    4 |      - |  95.22 KB |        8.82 |
| DirectRefitCall_Sequential5 | 87,366.522 μs | 20,569.224 μs | 1,127.4686 μs | 5.073 |    0.30 |    5 |      - |  46.33 KB |        4.29 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
