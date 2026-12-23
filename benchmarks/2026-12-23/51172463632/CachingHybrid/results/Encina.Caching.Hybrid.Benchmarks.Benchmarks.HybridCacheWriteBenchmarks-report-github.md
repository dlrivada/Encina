```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.992 μs | 1.9880 μs | 0.1090 μs |  0.79 |    0.03 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.144 μs | 4.2871 μs | 0.2350 μs |  2.15 |    0.07 | 0.1678 | 0.1526 |   2.97 KB |        2.82 |
| SetAsync                      | 3.789 μs | 1.7536 μs | 0.0961 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.762 μs | 0.4307 μs | 0.0236 μs |  0.99 |    0.02 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
