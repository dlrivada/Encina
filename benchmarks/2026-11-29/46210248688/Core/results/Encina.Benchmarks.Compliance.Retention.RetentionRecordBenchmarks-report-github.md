```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.111 μs | 0.0198 μs | 0.0296 μs |  1.00 |    0.02 |    2 | 0.0114 | 0.0076 |    1152 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.176 μs | 0.0240 μs | 0.0359 μs |  0.56 |    0.02 |    1 | 0.0057 | 0.0038 |     640 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.204 μs | 0.0343 μs | 0.0514 μs |  0.57 |    0.03 |    1 | 0.0057 | 0.0038 |     640 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.163 μs | 0.0253 μs | 0.0379 μs |  0.55 |    0.02 |    1 | 0.0057 | 0.0038 |     640 B |        0.56 |
