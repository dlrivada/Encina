```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.615 μs | 0.1361 μs | 0.0075 μs |  0.58 |    0.01 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.955 μs | 3.2957 μs | 0.1806 μs |  2.15 |    0.07 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 2.766 μs | 1.0005 μs | 0.0548 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.642 μs | 2.0016 μs | 0.1097 μs |  0.96 |    0.04 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
