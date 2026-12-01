```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 5.070 μs | 6.608 μs | 0.3622 μs |  1.53 |    0.11 | 0.0076 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.151 μs | 6.247 μs | 0.3424 μs |  1.86 |    0.11 | 0.0153 |      - |   2.39 KB |        2.27 |
| SetAsync                      | 3.314 μs | 2.253 μs | 0.1235 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.918 μs | 6.355 μs | 0.3483 μs |  0.88 |    0.10 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
