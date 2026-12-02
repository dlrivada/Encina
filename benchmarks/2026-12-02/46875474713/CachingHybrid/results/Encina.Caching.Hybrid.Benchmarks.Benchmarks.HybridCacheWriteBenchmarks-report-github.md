```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.987 μs | 0.2213 μs | 0.0121 μs |  0.81 |    0.01 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.129 μs | 2.1010 μs | 0.1152 μs |  2.20 |    0.04 | 0.1831 | 0.1678 |   3.56 KB |        3.38 |
| SetAsync                      | 3.701 μs | 1.1506 μs | 0.0631 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.748 μs | 1.5615 μs | 0.0856 μs |  1.01 |    0.02 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
