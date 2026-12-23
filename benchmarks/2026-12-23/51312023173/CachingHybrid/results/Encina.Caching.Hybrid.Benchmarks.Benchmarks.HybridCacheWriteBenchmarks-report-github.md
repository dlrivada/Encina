```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.178 μs | 0.5369 μs | 0.0294 μs |  0.78 |    0.02 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.017 μs | 6.0962 μs | 0.3342 μs |  1.81 |    0.11 | 0.0305 | 0.0153 |   2.98 KB |        2.82 |
| SetAsync                      | 2.778 μs | 1.1574 μs | 0.0634 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.617 μs | 5.6412 μs | 0.3092 μs |  0.94 |    0.10 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
