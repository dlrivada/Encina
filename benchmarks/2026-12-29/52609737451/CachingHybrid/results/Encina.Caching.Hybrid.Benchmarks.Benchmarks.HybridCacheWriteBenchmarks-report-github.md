```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.971 μs | 1.7324 μs | 0.0950 μs |  0.73 |    0.02 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.706 μs | 4.8131 μs | 0.2638 μs |  2.15 |    0.06 | 0.1831 | 0.1678 |   3.55 KB |        3.36 |
| SetAsync                      | 4.043 μs | 0.6898 μs | 0.0378 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 4.040 μs | 0.5397 μs | 0.0296 μs |  1.00 |    0.01 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
