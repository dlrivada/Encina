```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.913 μs | 4.277 μs | 0.2344 μs |  1.19 |    0.07 | 0.0076 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.209 μs | 7.750 μs | 0.4248 μs |  1.89 |    0.12 | 0.0305 | 0.0153 |   2.97 KB |        2.82 |
| SetAsync                      | 3.286 μs | 1.977 μs | 0.1084 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.040 μs | 4.938 μs | 0.2707 μs |  0.93 |    0.08 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
