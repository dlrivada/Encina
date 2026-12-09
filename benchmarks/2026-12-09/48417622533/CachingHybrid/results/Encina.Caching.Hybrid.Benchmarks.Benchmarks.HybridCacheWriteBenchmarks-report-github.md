```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.505 μs | 0.4811 μs | 0.0264 μs |  0.70 |    0.04 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.147 μs | 7.6880 μs | 0.4214 μs |  2.28 |    0.16 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 3.583 μs | 4.1844 μs | 0.2294 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.472 μs | 1.5129 μs | 0.0829 μs |  0.97 |    0.06 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
