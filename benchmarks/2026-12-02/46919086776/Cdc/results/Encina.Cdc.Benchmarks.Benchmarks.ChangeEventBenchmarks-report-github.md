```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.445 ns | 0.3350 ns | 0.0184 ns |  0.54 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.814 ns | 0.3921 ns | 0.0215 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.152 ns | 7.1037 ns | 0.3894 ns |  0.32 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.763 ns | 6.9585 ns | 0.3814 ns |  1.00 | 0.0033 |      56 B |        1.00 |
