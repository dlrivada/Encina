```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.833 μs | 0.7756 μs | 0.0425 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0095 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 3.270 μs | 0.9014 μs | 0.0494 μs |  1.78 |    0.04 |    2 | 0.0191 | 0.0153 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 4.989 μs | 2.9274 μs | 0.1605 μs |  2.72 |    0.09 |    3 | 0.0305 | 0.0229 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.662 μs | 2.2160 μs | 0.1215 μs |  3.09 |    0.09 |    3 | 0.0305 | 0.0229 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 5.056 μs | 2.5623 μs | 0.1405 μs |  2.76 |    0.09 |    3 | 0.0305 | 0.0229 |    2944 B |        2.97 |
