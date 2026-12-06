```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.36 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.579 μs | 0.0524 μs | 0.0769 μs |  0.53 |    0.05 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.659 μs | 0.2636 μs | 0.3695 μs |  2.24 |    0.20 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 2.982 μs | 0.1472 μs | 0.2111 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.089 μs | 0.1777 μs | 0.2659 μs |  1.04 |    0.11 | 0.0687 | 0.0648 |   1.17 KB |        1.11 |
