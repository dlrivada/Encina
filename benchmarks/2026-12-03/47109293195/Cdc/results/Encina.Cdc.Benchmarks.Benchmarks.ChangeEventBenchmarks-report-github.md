```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.382 ns | 1.0972 ns | 0.0601 ns |  0.58 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.774 ns | 0.1339 ns | 0.0073 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.464 ns | 0.9191 ns | 0.0504 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.813 ns | 1.8597 ns | 0.1019 ns |  1.00 | 0.0033 |      56 B |        1.00 |
