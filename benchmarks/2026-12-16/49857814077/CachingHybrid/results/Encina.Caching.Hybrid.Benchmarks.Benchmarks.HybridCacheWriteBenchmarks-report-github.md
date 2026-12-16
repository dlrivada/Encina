```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.120 μs | 0.5305 μs | 0.0291 μs |  0.77 |    0.03 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.966 μs | 7.0185 μs | 0.3847 μs |  2.16 |    0.14 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.770 μs | 2.1825 μs | 0.1196 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.660 μs | 3.2773 μs | 0.1796 μs |  0.96 |    0.07 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
