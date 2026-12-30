```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.013 μs | 0.8000 μs | 0.0439 μs |  0.62 |    0.03 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.060 μs | 2.9001 μs | 0.1590 μs |  2.49 |    0.12 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 3.239 μs | 3.1626 μs | 0.1734 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.409 μs | 4.0411 μs | 0.2215 μs |  1.05 |    0.08 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
