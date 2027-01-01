```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.399 μs | 2.5791 μs | 0.1414 μs |  1.19 |    0.05 | 0.0076 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 6.060 μs | 6.5504 μs | 0.3591 μs |  2.13 |    0.11 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.852 μs | 0.7643 μs | 0.0419 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.770 μs | 0.7690 μs | 0.0422 μs |  0.97 |    0.02 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
