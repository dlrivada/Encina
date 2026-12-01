```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.376 ns | 1.9568 ns | 0.1073 ns |  0.58 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.767 ns | 0.0141 ns | 0.0008 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.411 ns | 2.0122 ns | 0.1103 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.729 ns | 1.4350 ns | 0.0787 ns |  1.00 | 0.0033 |      56 B |        1.00 |
