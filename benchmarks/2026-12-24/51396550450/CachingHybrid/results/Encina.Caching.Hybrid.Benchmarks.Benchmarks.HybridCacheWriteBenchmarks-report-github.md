```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.341 μs | 1.4355 μs | 0.0787 μs |  0.86 |    0.09 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.401 μs | 4.1187 μs | 0.2258 μs |  2.36 |    0.24 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.731 μs | 5.2667 μs | 0.2887 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.903 μs | 0.7708 μs | 0.0423 μs |  1.07 |    0.10 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
