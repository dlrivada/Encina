```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.667 μs | 0.1721 μs | 0.0094 μs |  0.57 |    0.01 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.605 μs | 3.9454 μs | 0.2163 μs |  2.25 |    0.07 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 2.935 μs | 0.4573 μs | 0.0251 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.978 μs | 2.1030 μs | 0.1153 μs |  1.01 |    0.03 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
