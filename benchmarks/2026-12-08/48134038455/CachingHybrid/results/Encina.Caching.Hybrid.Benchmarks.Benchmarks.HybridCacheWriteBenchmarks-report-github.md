```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.59 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.342 μs | 5.2174 μs | 0.2860 μs |  0.84 |    0.06 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.694 μs | 2.3618 μs | 0.1295 μs |  2.18 |    0.03 | 0.1373 | 0.1221 |   2.39 KB |        2.27 |
| SetAsync                      | 3.993 μs | 0.6987 μs | 0.0383 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 4.057 μs | 0.2629 μs | 0.0144 μs |  1.02 |    0.01 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
