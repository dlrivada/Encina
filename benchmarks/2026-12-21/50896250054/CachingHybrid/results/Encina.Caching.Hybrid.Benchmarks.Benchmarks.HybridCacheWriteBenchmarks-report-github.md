```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.306 μs | 0.7485 μs | 0.0410 μs |  0.85 |    0.01 | 0.0458 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 9.022 μs | 6.7623 μs | 0.3707 μs |  2.31 |    0.08 | 0.0916 | 0.0763 |   2.39 KB |        2.27 |
| SetAsync                      | 3.908 μs | 0.5837 μs | 0.0320 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.556 μs | 1.4281 μs | 0.0783 μs |  0.91 |    0.02 | 0.0381 | 0.0305 |   1.06 KB |        1.01 |
