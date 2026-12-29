```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.155 μs | 0.4449 μs | 0.0244 μs |  0.81 |    0.06 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.290 μs | 0.6442 μs | 0.0353 μs |  2.36 |    0.18 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.675 μs | 4.3666 μs | 0.2393 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.819 μs | 3.4272 μs | 0.1879 μs |  1.06 |    0.10 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
