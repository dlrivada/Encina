```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.219 μs | 0.0334 μs | 0.0500 μs |  1.00 |    0.00 |    2 | 0.0420 | 0.0191 |    1120 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.486 μs | 0.0249 μs | 0.0365 μs |  0.67 |    0.02 |    1 | 0.0229 | 0.0210 |     608 B |        0.54 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.461 μs | 0.0288 μs | 0.0422 μs |  0.66 |    0.02 |    1 | 0.0229 | 0.0210 |     608 B |        0.54 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.424 μs | 0.0243 μs | 0.0363 μs |  0.64 |    0.02 |    1 | 0.0229 | 0.0210 |     608 B |        0.54 |
