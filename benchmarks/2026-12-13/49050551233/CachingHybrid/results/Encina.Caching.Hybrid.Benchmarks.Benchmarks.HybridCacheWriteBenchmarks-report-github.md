```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 4.661 μs | 0.1764 μs | 0.2640 μs |  1.45 |    0.19 | 0.0076 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.024 μs | 0.3026 μs | 0.4340 μs |  1.88 |    0.25 | 0.0153 |      - |   2.39 KB |        2.27 |
| SetAsync                      | 3.246 μs | 0.2424 μs | 0.3476 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.169 μs | 0.2554 μs | 0.3580 μs |  0.99 |    0.16 | 0.0114 | 0.0076 |   1.17 KB |        1.11 |
