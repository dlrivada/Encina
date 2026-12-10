```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 14.439 ns |  4.7172 ns | 0.2586 ns |  0.52 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.209 ns |  0.2337 ns | 0.0128 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.417 ns |  1.0939 ns | 0.0600 ns |  0.30 |    0.01 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 28.041 ns | 16.5754 ns | 0.9086 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
