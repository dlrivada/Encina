```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.309 μs | 2.017 μs | 0.1106 μs |  0.78 |    0.06 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.144 μs | 4.656 μs | 0.2552 μs |  1.75 |    0.15 | 0.0305 | 0.0153 |   2.98 KB |        2.82 |
| SetAsync                      | 2.960 μs | 4.687 μs | 0.2569 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.995 μs | 2.832 μs | 0.1552 μs |  1.02 |    0.09 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
