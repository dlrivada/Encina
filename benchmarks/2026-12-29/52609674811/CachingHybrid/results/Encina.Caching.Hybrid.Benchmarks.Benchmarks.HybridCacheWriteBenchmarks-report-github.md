```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.079 μs | 0.6329 μs | 0.0347 μs |  0.79 |    0.01 | 0.0687 | 0.0038 |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.645 μs | 4.7348 μs | 0.2595 μs |  2.23 |    0.07 | 0.1678 | 0.1526 |   2.98 KB |        2.82 |
| SetAsync                      | 3.877 μs | 1.2072 μs | 0.0662 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.975 μs | 1.4115 μs | 0.0774 μs |  1.03 |    0.02 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
