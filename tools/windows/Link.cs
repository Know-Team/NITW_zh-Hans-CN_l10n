using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

// The patch ships one replacement assembly. The intermediate helper is never installed.
public static class Link {
    static ModuleDefinition game;
    static TypeReference Rebind(TypeReference t) {
        if(t is ArrayType) return new ArrayType(Rebind(((ArrayType)t).ElementType));
        if(t is ByReferenceType) return new ByReferenceType(Rebind(((ByReferenceType)t).ElementType));
        if(t.Scope.Name=="Assembly-CSharp") return game.GetType(t.FullName);
        return game.ImportReference(t);
    }
    static void Main(string[] args) {
        using(var a=AssemblyDefinition.ReadAssembly(args[0]))
        using(var b=AssemblyDefinition.ReadAssembly(args[1])) {
            game=a.MainModule;
            var h=b.MainModule.GetType("PersonalMenu");
            var injected=new TypeDefinition("",h.Name,TypeAttributes.Abstract|TypeAttributes.Sealed|TypeAttributes.BeforeFieldInit,game.TypeSystem.Object);
            game.Types.Add(injected);
            foreach(var f in h.Fields) injected.Fields.Add(new FieldDefinition(f.Name,f.Attributes,Rebind(f.FieldType)));
            foreach(var m in h.Methods){
                var def=new MethodDefinition(m.Name,m.Attributes,Rebind(m.ReturnType));
                foreach(var p in m.Parameters)def.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,Rebind(p.ParameterType)));
                injected.Methods.Add(def);
            }
            foreach(var m in h.Methods) {
                if(m.Body.HasExceptionHandlers)throw new Exception(m.Name);
                var dest=injected.Methods.Single(x=>x.Name==m.Name);
                var body=dest.Body;
                body.InitLocals=m.Body.InitLocals;
                foreach(var v in m.Body.Variables) body.Variables.Add(new VariableDefinition(Rebind(v.VariableType)));
                foreach(var i in m.Body.Instructions)body.Instructions.Add(Instruction.Create(OpCodes.Nop));
                Func<Instruction,Instruction> map=x=>body.Instructions[m.Body.Instructions.IndexOf(x)];
                foreach(var i in m.Body.Instructions) {
                    var j=map(i);
                    j.OpCode=i.OpCode;
                    object x=i.Operand;
                    if(x is Instruction)x=map((Instruction)x);
                    else if(x is Instruction[])x=((Instruction[])x).Select(map).ToArray();
                    else if(x is ParameterDefinition)x=dest.Parameters[((ParameterDefinition)x).Index];
                    else if(x is VariableDefinition)x=body.Variables[((VariableDefinition)x).Index];
                    else if(x is TypeReference)x=Rebind((TypeReference)x);
                    else if(x is MethodReference){
                        var r=(MethodReference)x;
                        if(r.DeclaringType==h)x=injected.Methods.Single(k=>k.Name==r.Name);
                        else if(r.DeclaringType.Scope.Name=="Assembly-CSharp")x=game.GetType(r.DeclaringType.FullName).Methods.Single(k=>k.FullName==r.FullName);
                        else x=game.ImportReference(r);
                    } else if(x is FieldReference){
                        var r=(FieldReference)x;
                        if(r.DeclaringType==h)x=injected.Fields.Single(k=>k.Name==r.Name);
                        else if(r.DeclaringType.Scope.Name=="Assembly-CSharp")x=game.GetType(r.DeclaringType.FullName).Fields.Single(k=>k.FullName==r.FullName);
                        else x=game.ImportReference(r);
                    }
                    j.Operand=x;
                }
            }
            if(game.AssemblyReferences.Any(x=>x.Name=="PersonalMenu" || x.Name=="Assembly-CSharp")) throw new Exception("Unexpected dependency");
            a.Write(args[2]);
        }
    }
}
