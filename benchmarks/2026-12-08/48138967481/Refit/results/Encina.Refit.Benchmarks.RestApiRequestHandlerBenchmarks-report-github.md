```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       6.135 μs |      1.642 μs |     0.0900 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |      23.335 μs |      1.599 μs |     0.0876 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.95 |
| DirectRefitCall_Baseline    |  42,768.776 μs |  6,289.472 μs |   344.7472 μs | 1.000 |    0.00 |    3 |      - |   9.45 KB |        1.00 |
| DirectRefitCall_Batch10     |  43,825.112 μs |  9,936.061 μs |   544.6290 μs | 1.025 |    0.01 |    3 |      - |   95.5 KB |       10.11 |
| DirectRefitCall_Sequential5 | 205,591.276 μs | 25,845.673 μs | 1,416.6885 μs | 4.807 |    0.04 |    4 |      - |  63.43 KB |        6.72 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
