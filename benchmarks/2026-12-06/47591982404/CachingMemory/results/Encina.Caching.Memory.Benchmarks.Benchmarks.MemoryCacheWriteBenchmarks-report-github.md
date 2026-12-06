```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.19 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.651 μs | 0.0181 μs | 0.0271 μs |  0.49 |    0.03 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.599 μs | 0.2178 μs | 0.3123 μs |  1.07 |    0.11 | 0.0458 | 0.0420 |     815 B |        1.16 |
| SetAsync                      | 3.362 μs | 0.1335 μs | 0.1828 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
