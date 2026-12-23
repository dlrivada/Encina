```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.380 μs | 1.087 μs | 0.0596 μs |  0.96 |    0.03 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.230 μs | 8.200 μs | 0.4495 μs |  2.11 |    0.16 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.481 μs | 1.030 μs | 0.0564 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.487 μs | 1.166 μs | 0.0639 μs |  1.00 |    0.03 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
