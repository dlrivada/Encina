```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | Mean          | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.983 μs |     0.0753 μs |     0.1104 μs | 0.001 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.88 |
| EncinaRefitCall_Batch10     |     16.038 μs |     0.1023 μs |     0.1530 μs | 0.002 |    0.00 |    2 | 0.2136 |  18.41 KB |        1.85 |
| DirectRefitCall_Baseline    |  9,144.842 μs |   659.2643 μs |   966.3412 μs | 1.000 |    0.00 |    3 |      - |   9.95 KB |        1.00 |
| DirectRefitCall_Batch10     | 13,092.296 μs | 1,836.6365 μs | 2,451.8572 μs | 1.448 |    0.31 |    4 |      - |  95.23 KB |        9.58 |
| DirectRefitCall_Sequential5 | 46,867.626 μs | 3,697.8576 μs | 5,420.2721 μs | 5.183 |    0.82 |    5 |      - |  45.92 KB |        4.62 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
