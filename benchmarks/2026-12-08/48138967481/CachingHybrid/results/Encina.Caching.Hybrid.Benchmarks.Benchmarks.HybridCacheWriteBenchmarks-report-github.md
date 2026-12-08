```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.612 μs | 0.2299 μs | 0.0126 μs |  0.58 |    0.01 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.760 μs | 8.4317 μs | 0.4622 μs |  2.42 |    0.15 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 2.792 μs | 1.0218 μs | 0.0560 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.908 μs | 1.8188 μs | 0.0997 μs |  1.04 |    0.04 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
