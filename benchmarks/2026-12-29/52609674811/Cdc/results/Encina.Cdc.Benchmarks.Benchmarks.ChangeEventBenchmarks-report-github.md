```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 15.553 ns | 11.5289 ns | 0.6319 ns |  0.56 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.221 ns |  0.4432 ns | 0.0243 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.817 ns |  1.8036 ns | 0.0989 ns |  0.32 |    0.00 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 27.770 ns |  3.3021 ns | 0.1810 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
