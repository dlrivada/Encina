```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.132 μs | 0.0114 μs | 0.0170 μs |  0.75 |    0.04 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.250 μs | 0.2210 μs | 0.3169 μs |  2.20 |    0.17 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.855 μs | 0.1271 μs | 0.1739 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.872 μs | 0.1372 μs | 0.2011 μs |  1.01 |    0.09 | 0.0114 | 0.0076 |   1.18 KB |        1.12 |
