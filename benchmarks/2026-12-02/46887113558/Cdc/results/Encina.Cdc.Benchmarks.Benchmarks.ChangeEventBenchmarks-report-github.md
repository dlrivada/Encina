```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 16.854 ns | 1.8008 ns | 0.0987 ns |  0.57 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.781 ns | 0.5279 ns | 0.0289 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.177 ns | 0.2803 ns | 0.0154 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.623 ns | 0.3191 ns | 0.0175 ns |  1.00 | 0.0033 |      56 B |        1.00 |
