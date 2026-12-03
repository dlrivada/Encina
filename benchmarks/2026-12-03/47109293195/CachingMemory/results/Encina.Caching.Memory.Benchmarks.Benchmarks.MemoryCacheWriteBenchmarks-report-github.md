```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.640 μs | 0.2652 μs | 0.0145 μs |  0.54 |    0.02 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.941 μs | 0.9991 μs | 0.0548 μs |  0.97 |    0.04 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.021 μs | 2.7386 μs | 0.1501 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
