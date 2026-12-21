```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.942 μs | 0.1826 μs | 0.0100 μs |  0.93 |    0.08 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.223 μs | 1.5365 μs | 0.0842 μs |  1.06 |    0.09 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.102 μs | 3.6240 μs | 0.1986 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
