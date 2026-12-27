```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.620 μs | 0.0951 μs | 0.1423 μs |  0.80 |    0.06 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.749 μs | 0.2956 μs | 0.4239 μs |  1.75 |    0.16 | 0.0153 |      - |   2.39 KB |        2.27 |
| SetAsync                      | 3.303 μs | 0.1199 μs | 0.1681 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.559 μs | 0.1827 μs | 0.2735 μs |  1.08 |    0.10 | 0.0114 | 0.0076 |   1.16 KB |        1.10 |
