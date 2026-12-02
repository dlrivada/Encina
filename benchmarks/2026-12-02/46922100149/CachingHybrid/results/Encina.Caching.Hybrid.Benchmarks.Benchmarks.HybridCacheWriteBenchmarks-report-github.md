```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.616 μs | 0.3613 μs | 0.0198 μs |  0.64 |    0.04 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.611 μs | 4.6815 μs | 0.2566 μs |  2.21 |    0.17 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 2.546 μs | 3.5108 μs | 0.1924 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.656 μs | 0.7403 μs | 0.0406 μs |  1.05 |    0.07 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
