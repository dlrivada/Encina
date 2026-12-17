```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.019 μs | 0.6653 μs | 0.0365 μs |  0.81 |    0.02 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.622 μs | 3.3778 μs | 0.1852 μs |  2.32 |    0.08 | 0.1678 | 0.1526 |   2.97 KB |        2.82 |
| SetAsync                      | 3.722 μs | 2.1311 μs | 0.1168 μs |  1.00 |    0.00 | 0.0610 | 0.0534 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.710 μs | 0.8808 μs | 0.0483 μs |  1.00 |    0.03 | 0.0610 | 0.0534 |   1.06 KB |        1.01 |
