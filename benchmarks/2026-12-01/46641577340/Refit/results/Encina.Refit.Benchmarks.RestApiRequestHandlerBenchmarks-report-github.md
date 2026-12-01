```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      8.295 μs |      0.4905 μs |     0.0269 μs | 0.001 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.95 |
| EncinaRefitCall_Batch10     |     29.944 μs |      0.4798 μs |     0.0263 μs | 0.002 |    0.00 |    2 | 1.0986 |   18.4 KB |        2.00 |
| DirectRefitCall_Baseline    | 15,984.907 μs |  4,915.9560 μs |   269.4601 μs | 1.000 |    0.00 |    3 |      - |    9.2 KB |        1.00 |
| DirectRefitCall_Batch10     | 21,735.355 μs | 60,564.4837 μs | 3,319.7437 μs | 1.360 |    0.18 |    4 |      - |  95.26 KB |       10.35 |
| DirectRefitCall_Sequential5 | 79,576.890 μs | 32,288.1458 μs | 1,769.8222 μs | 4.979 |    0.12 |    5 |      - |  46.05 KB |        5.00 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
