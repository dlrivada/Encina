```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.349 μs | 2.051 μs | 0.1124 μs |  1.10 |    0.05 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.309 μs | 6.583 μs | 0.3609 μs |  1.75 |    0.12 | 0.0305 | 0.0153 |   2.97 KB |        2.82 |
| SetAsync                      | 3.042 μs | 1.921 μs | 0.1053 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.014 μs | 1.051 μs | 0.0576 μs |  0.99 |    0.03 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
