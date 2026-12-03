```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.353 μs | 1.3461 μs | 0.0738 μs |  0.67 |    0.02 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.856 μs | 4.0689 μs | 0.2230 μs |  1.95 |    0.06 | 0.1373 | 0.1221 |   2.39 KB |        2.27 |
| SetAsync                      | 3.508 μs | 0.3597 μs | 0.0197 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.625 μs | 2.1071 μs | 0.1155 μs |  1.03 |    0.03 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
