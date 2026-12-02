```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.72GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.087 μs | 2.1067 μs | 0.1155 μs |  0.79 |    0.03 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.384 μs | 3.5979 μs | 0.1972 μs |  2.15 |    0.07 | 0.1678 | 0.1526 |   2.98 KB |        2.82 |
| SetAsync                      | 3.903 μs | 2.0768 μs | 0.1138 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.870 μs | 0.4878 μs | 0.0267 μs |  0.99 |    0.03 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
