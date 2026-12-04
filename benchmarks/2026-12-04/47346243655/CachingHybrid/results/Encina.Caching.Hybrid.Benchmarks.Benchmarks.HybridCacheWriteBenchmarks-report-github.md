```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 4.282 μs | 6.081 μs | 0.3333 μs |  1.27 |    0.10 | 0.0076 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.373 μs | 6.578 μs | 0.3606 μs |  1.89 |    0.11 | 0.0153 |      - |   2.39 KB |        2.27 |
| SetAsync                      | 3.369 μs | 2.582 μs | 0.1415 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.195 μs | 2.483 μs | 0.1361 μs |  0.95 |    0.05 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
