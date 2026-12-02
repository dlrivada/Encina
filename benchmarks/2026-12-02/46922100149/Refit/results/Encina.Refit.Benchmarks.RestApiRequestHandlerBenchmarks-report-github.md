```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.7 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error             | StdDev          | Median         | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|------------------:|----------------:|---------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |                NA |              NA |             NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       4.953 μs |         0.5421 μs |       0.0297 μs |       4.941 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.43 |
| EncinaRefitCall_Batch10     |      16.077 μs |         1.5598 μs |       0.0855 μs |      16.113 μs | 0.000 |    0.00 |    2 | 0.2136 |  18.41 KB |        0.91 |
| DirectRefitCall_Baseline    | 109,974.652 μs |    22,121.2247 μs |   1,212.5390 μs | 110,090.992 μs | 1.000 |    0.00 |    3 |      - |  20.23 KB |        1.00 |
| DirectRefitCall_Sequential5 | 473,343.904 μs |   216,573.2318 μs |  11,871.1097 μs | 467,534.744 μs | 4.304 |    0.10 |    4 |      - |  99.19 KB |        4.90 |
| DirectRefitCall_Batch10     | 621,987.483 μs | 8,529,129.9778 μs | 467,510.3962 μs | 359,187.483 μs | 5.656 |    3.68 |    5 |      - | 103.06 KB |        5.09 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
