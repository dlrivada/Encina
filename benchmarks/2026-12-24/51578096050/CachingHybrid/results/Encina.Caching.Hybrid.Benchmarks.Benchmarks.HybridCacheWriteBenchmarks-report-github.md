```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.538 μs | 0.5810 μs | 0.0318 μs |  0.88 |    0.05 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.959 μs | 6.6963 μs | 0.3670 μs |  2.06 |    0.15 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.900 μs | 3.2089 μs | 0.1759 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.888 μs | 1.1944 μs | 0.0655 μs |  1.00 |    0.05 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
