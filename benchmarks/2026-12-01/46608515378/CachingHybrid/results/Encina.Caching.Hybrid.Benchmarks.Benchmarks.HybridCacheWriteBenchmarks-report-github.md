```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.410 μs | 0.7163 μs | 0.0393 μs |  0.74 |    0.01 | 0.0648 |      - |   1.11 KB |        1.07 |
| RemoveByTagAsync              | 7.181 μs | 7.7271 μs | 0.4236 μs |  2.20 |    0.11 | 0.1450 | 0.1373 |   2.39 KB |        2.30 |
| SetAsync                      | 3.262 μs | 0.6760 μs | 0.0371 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.04 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.327 μs | 1.7155 μs | 0.0940 μs |  1.02 |    0.03 | 0.0610 | 0.0572 |   1.05 KB |        1.01 |
