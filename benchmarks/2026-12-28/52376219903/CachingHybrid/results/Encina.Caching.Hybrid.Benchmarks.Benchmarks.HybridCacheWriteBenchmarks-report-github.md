```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.191 μs | 1.0734 μs | 0.0588 μs |  0.94 |    0.02 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.427 μs | 6.1848 μs | 0.3390 μs |  2.47 |    0.09 | 0.1373 | 0.1221 |   2.39 KB |        2.27 |
| SetAsync                      | 3.406 μs | 0.3683 μs | 0.0202 μs |  1.00 |    0.00 | 0.0610 | 0.0534 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.769 μs | 0.6126 μs | 0.0336 μs |  1.11 |    0.01 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
