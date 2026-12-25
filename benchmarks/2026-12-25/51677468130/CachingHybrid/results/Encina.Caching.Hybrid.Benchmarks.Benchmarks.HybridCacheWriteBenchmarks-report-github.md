```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.959 μs | 0.0590 μs | 0.0847 μs |  0.66 |    0.04 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 9.487 μs | 0.2641 μs | 0.3788 μs |  2.12 |    0.13 | 0.1373 | 0.1221 |   2.39 KB |        2.27 |
| SetAsync                      | 4.489 μs | 0.1509 μs | 0.2164 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 4.499 μs | 0.3148 μs | 0.4614 μs |  1.00 |    0.11 | 0.0725 | 0.0687 |    1.2 KB |        1.14 |
