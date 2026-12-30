```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.056 ns |  1.8176 ns | 0.0996 ns |  0.59 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.521 ns |  0.1896 ns | 0.0104 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.057 ns |  0.5521 ns | 0.0303 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 30.395 ns | 10.8898 ns | 0.5969 ns |  1.00 | 0.0033 |      56 B |        1.00 |
